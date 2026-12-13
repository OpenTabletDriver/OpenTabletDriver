using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using OpenTabletDriver.Plugin;
using OpenTabletDriver.Plugin.Logging;

namespace OpenTabletDriver.UX.Tools
{
    public sealed class LogDataStore : INotifyCollectionChanged, ICollection<LogMessage>
    {
        public LogDataStore(IEnumerable<LogMessage> currentMessages)
        {
            foreach (var message in currentMessages)
            {
                EnqueueMessage(message);
            }
            filteredMessages = new Queue<LogMessage>(GetFilteredMessages());
        }

        private const int MAX_NUM_MESSAGES = 250;

        private readonly LinkedList<LogMessage> messages = new();
        private readonly Dictionary<LogLevel, Queue<LinkedListNode<LogMessage>>> levelNodes = new();
        private Queue<LogMessage> filteredMessages;

        private LogLevel filter = LogLevel.Info;
        public LogLevel Filter
        {
            set
            {
                this.filter = value;
                filteredMessages = new Queue<LogMessage>(GetFilteredMessages());
                OnCollectionChanged();
            }
            get => this.filter;
        }

        public int Count => filteredMessages.Count;

        public bool IsReadOnly => false;

        public event NotifyCollectionChangedEventHandler? CollectionChanged;

        public void Add(LogMessage message)
        {
            EnqueueMessage(message);

            if (message.Level >= this.Filter)
            {
                this.filteredMessages.Enqueue(message);
                while (this.filteredMessages.Count > MAX_NUM_MESSAGES)
                    this.filteredMessages.TryDequeue(out _);

                OnCollectionChanged(NotifyCollectionChangedAction.Add, message);
            }
        }

        private void EnqueueMessage(LogMessage message)
        {
            var node = this.messages.AddLast(message);
            if (!this.levelNodes.TryGetValue(message.Level, out var nodes))
            {
                nodes = new Queue<LinkedListNode<LogMessage>>();
                this.levelNodes[message.Level] = nodes;
            }
            nodes.Enqueue(node);

            while (nodes.Count > MAX_NUM_MESSAGES)
                this.messages.Remove(nodes.Dequeue());
        }

        private void OnCollectionChanged(NotifyCollectionChangedAction action = NotifyCollectionChangedAction.Reset)
        {
            var args = new NotifyCollectionChangedEventArgs(action);
            CollectionChanged?.Invoke(this, args);
        }

        private void OnCollectionChanged(NotifyCollectionChangedAction action, object obj)
        {
            var args = new NotifyCollectionChangedEventArgs(action, obj);
            CollectionChanged?.Invoke(this, args);
        }

        private IEnumerable<LogMessage> GetFilteredMessages()
        {
            return (from message in this.messages
                    where message.Level >= Filter
                    select message).TakeLast(MAX_NUM_MESSAGES);
        }

        IEnumerator<LogMessage> IEnumerable<LogMessage>.GetEnumerator()
        {
            return this.filteredMessages.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return (this.filteredMessages as IEnumerable).GetEnumerator();
        }

        void ICollection<LogMessage>.Clear()
        {
            this.messages.Clear();
            this.levelNodes.Clear();
            this.filteredMessages.Clear();
        }

        bool ICollection<LogMessage>.Contains(LogMessage item)
        {
            return this.messages.Contains(item);
        }

        void ICollection<LogMessage>.CopyTo(LogMessage[] array, int arrayIndex)
        {
            messages.CopyTo(array, arrayIndex);
        }

        bool ICollection<LogMessage>.Remove(LogMessage item)
        {
            throw new NotSupportedException();
        }
    }
}
