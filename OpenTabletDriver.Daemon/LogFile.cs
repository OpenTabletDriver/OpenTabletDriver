using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using OpenTabletDriver.Plugin.Logging;
using SysDirectory = System.IO.Directory;

namespace OpenTabletDriver.Daemon
{
    /// <summary>
    /// Dedicated internal JSON serializer context for non-indented LogMessages.
    /// </summary>
    [JsonSerializable(typeof(LogMessage))]
    // ReSharper disable once ClassNeverInstantiated.Global
    internal partial class LogMessageSerializerContext : JsonSerializerContext;

    /// <summary>
    /// JSONL file for <see cref="LogMessage"/>.
    /// </summary>
    public sealed class LogFile : IDisposable
    {
        private const int MAX_LOG_FILES = 20;
        private readonly string _fileName;
        private readonly Channel<LogMessage> _channel = Channel.CreateUnbounded<LogMessage>();
        private readonly CancellationTokenSource _cts = new CancellationTokenSource();
        private bool _disposed;

        public string Directory { get; }

        public LogFile(string logDirectory)
        {
            Directory = logDirectory;
            PrepareDirectory(logDirectory);

            int? i = null;
            var currentDate = DateTime.Now;
            string? logFile;

            while (File.Exists(logFile = GetFileName(Directory, currentDate, i)))
                i = (i + 1) ?? 1;

            _fileName = logFile;

            Task.Factory.StartNew(async () =>
            {
                var token = _cts.Token;
                await using var writer = File.Open(_fileName, FileMode.CreateNew, FileAccess.Write, FileShare.ReadWrite);

                // replicate JSONL
                await foreach (var logMessage in _channel.Reader.ReadAllAsync(token))
                {
                    await JsonSerializer.SerializeAsync(writer, logMessage, LogMessageSerializerContext.Default.LogMessage, token);
                    // despite Async options being available for the below methods,
                    //     we are intentionally synchronous to ensure we write this iteration to completion
                    writer.Write(NewLine);
                    writer.Flush();
                }
            }, _cts.Token, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        }

        private static ReadOnlySpan<byte> NewLine => [(byte)'\n'];

        public void Write(LogMessage message)
        {
            while (!_channel.Writer.TryWrite(message)) ;
        }

        public IEnumerable<LogMessage> Read()
        {
            using var file = File.Open(_fileName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(file);

            while (reader.ReadLine() is { } line)
            {
                LogMessage? logMessage = null;

                try
                {
                    logMessage = JsonSerializer.Deserialize<LogMessage>(line, LogMessageSerializerContext.Default.LogMessage);
                }
                catch
                {
                    // ignored
                }

                if (logMessage != null)
                    yield return logMessage;
            }
        }

        private static string GetFileName(string directory, DateTime date, int? index = null)
        {
            var fileName = date.ToUniversalTime().ToString("u").Replace(":", "_");
            if (index.HasValue)
                fileName += $"-{index.Value}";
            fileName += ".log.jsonl";
            return Path.Combine(directory, fileName);
        }

        private static void PrepareDirectory(string directory)
        {
            if (!SysDirectory.Exists(directory))
                SysDirectory.CreateDirectory(directory);

            var files = SysDirectory.GetFiles(directory, "*.log.json");
            if (files.Length < MAX_LOG_FILES)
                return;

            Array.Sort(files);

            for (var i = 0; i <= files.Length - MAX_LOG_FILES; i++)
            {
                try
                {
                    File.Delete(files[i]);
                }
                catch
                {
                    // ignored
                }
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _cts.Cancel();
            _cts.Dispose();

            _disposed = true;
        }
    }
}
