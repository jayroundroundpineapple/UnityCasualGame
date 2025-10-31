using UnityEngine;
using System.Collections.Generic;
using System;

namespace SDKManager
{
    /// <summary>
    /// 任务优先级：高（关键回调）> 中（广告预加载）> 低（打点/日志）
    /// </summary>
    public enum TaskPriority
    {
        High,
        Medium,
        Low
    }

    /// <summary>
    /// 任务封装类
    /// </summary>
    public class ScheduledTask
    {
        public Action Action { get; }
        public TaskPriority Priority { get; }
        public string Name { get; } // 任务名称

        public ScheduledTask(Action action, TaskPriority priority, string name)
        {
            Action = action;
            Priority = priority;
            Name = name;
        }
    }

    /// <summary>
    /// 全局任务调度器：控制任务执行频率，避免主线程阻塞
    /// </summary>
    public class TaskScheduler : MonoBehaviour
    {
        public static TaskScheduler Instance { get; private set; }

        // 按优先级分队列
        private readonly Queue<ScheduledTask> _highPriorityQueue = new();
        private readonly Queue<ScheduledTask> _mediumPriorityQueue = new();
        private readonly Queue<ScheduledTask> _lowPriorityQueue = new();

        // 每帧最大执行任务数
        [SerializeField] private int _maxTasksPerFrame = 2;

        // 线程安全锁（避免多线程操作队列）
        private readonly object _queueLock = new();

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }


        /// <summary>
        /// 添加任务到调度队列
        /// </summary>
        public void AddTask(Action action, TaskPriority priority, string taskName)
        {
            if (action == null)
            {
                AndroidLog.E("TaskScheduler", $"空任务跳过！任务名：{taskName}");
                return;
            }

            lock (_queueLock)
            {
                switch (priority)
                {
                    case TaskPriority.High:
                        _highPriorityQueue.Enqueue(new ScheduledTask(action, priority, taskName));
                        break;
                    case TaskPriority.Medium:
                        _mediumPriorityQueue.Enqueue(new ScheduledTask(action, priority, taskName));
                        break;
                    case TaskPriority.Low:
                        _lowPriorityQueue.Enqueue(new ScheduledTask(action, priority, taskName));
                        break;
                }
                AndroidLog.D("TaskScheduler", $"添加任务：{taskName} | 优先级：{priority} | 队列长度：{GetQueueLength(priority)}");
            }
        }


        /// <summary>
        /// 每帧执行任务（按优先级顺序，控制执行数量）
        /// </summary>
        private void Update()
        {
            int executedCount = 0;

            // 1. 先执行高优先级任务（客户端回调等关键逻辑）
            executedCount += ExecuteQueueTasks(_highPriorityQueue, executedCount);

            // 2. 再执行中优先级任务（广告预加载）
            if (executedCount < _maxTasksPerFrame)
            {
                executedCount += ExecuteQueueTasks(_mediumPriorityQueue, executedCount);
            }

            // 3. 最后执行低优先级任务（打点/日志）
            if (executedCount < _maxTasksPerFrame)
            {
                ExecuteQueueTasks(_lowPriorityQueue, executedCount);
            }
        }


        /// <summary>
        /// 执行指定队列的任务，返回已执行数量
        /// </summary>
        private int ExecuteQueueTasks(Queue<ScheduledTask> queue, int currentExecuted)
        {
            int executed = 0;
            lock (_queueLock)
            {
                while (queue.Count > 0 && currentExecuted + executed < _maxTasksPerFrame)
                {
                    var task = queue.Dequeue();
                    try
                    {
                        AndroidLog.D("TaskScheduler", $"执行任务：{task.Name} | 剩余队列：{queue.Count}");
                        task.Action.Invoke();
                        executed++;
                    }
                    catch (Exception ex)
                    {
                        AndroidLog.E("TaskScheduler", $"任务{task.Name}执行异常：{ex.Message}");
                    }
                }
            }
            return executed;
        }


        /// <summary>
        /// 获取队列长度（调试用）
        /// </summary>
        private int GetQueueLength(TaskPriority priority)
        {
            lock (_queueLock)
            {
                return priority switch
                {
                    TaskPriority.High => _highPriorityQueue.Count,
                    TaskPriority.Medium => _mediumPriorityQueue.Count,
                    TaskPriority.Low => _lowPriorityQueue.Count,
                    _ => 0
                };
            }
        }


        /// <summary>
        /// 清理所有任务（如场景切换时）
        /// </summary>
        public void ClearAllTasks()
        {
            lock (_queueLock)
            {
                _highPriorityQueue.Clear();
                _mediumPriorityQueue.Clear();
                _lowPriorityQueue.Clear();
                AndroidLog.D("TaskScheduler", "所有任务已清理");
            }
        }
    }
}