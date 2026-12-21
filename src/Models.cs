using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace HuaDiao
{
    public enum TaskFilter
    {
        All = 0,
        Pending = 1,
        Completed = 2
    }

    [DataContract]
    public class TaskItem
    {
        [DataMember(Order = 1)]
        public string Id { get; set; }

        [DataMember(Order = 2)]
        public string Title { get; set; }

        // 0 = 高，1 = 中，2 = 低
        [DataMember(Order = 3)]
        public int Priority { get; set; }

        [DataMember(Order = 4)]
        public bool Completed { get; set; }

        [DataMember(Order = 5)]
        public long CreatedAt { get; set; }

        [DataMember(Order = 6)]
        public long CompletedAt { get; set; }
    }

    [DataContract]
    public class AppState
    {
        [DataMember(Order = 1)]
        public List<TaskItem> Tasks { get; set; }

        [DataMember(Order = 2)]
        public int WindowX { get; set; }

        [DataMember(Order = 3)]
        public int WindowY { get; set; }

        [DataMember(Order = 4)]
        public bool HasWindowPos { get; set; }

        public AppState()
        {
            Tasks = new List<TaskItem>();
        }
    }

    public class TaskStore
    {
        private static readonly DataContractJsonSerializer Serializer =
            new DataContractJsonSerializer(typeof(AppState));

        public string DataDir { get; private set; }

        public string DataFile
        {
            get { return Path.Combine(DataDir, "tasks.json"); }
        }

        public string ErrorLog
        {
            get { return Path.Combine(DataDir, "error.log"); }
        }

        public TaskStore(string overrideDir)
        {
            string env = Environment.GetEnvironmentVariable("HUADIAO_DATA_DIR");
            if (!string.IsNullOrEmpty(env))
                DataDir = env;
            else if (!string.IsNullOrEmpty(overrideDir))
                DataDir = overrideDir;
            else
                DataDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "HuaDiao");
        }

        public AppState Load(out string warning)
        {
            warning = null;
            if (!File.Exists(DataFile)) return new AppState();
            try
            {
                AppState state;
                using (FileStream fs = new FileStream(DataFile, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    state = Serializer.ReadObject(fs) as AppState;
                }
                if (state == null) throw new InvalidDataException("empty state");
                Normalize(state);
                return state;
            }
            catch (Exception ex)
            {
                warning = "原任务记录无法读取，已备份并新建清单。";
                try
                {
                    string backup = Path.Combine(
                        DataDir,
                        "tasks.corrupt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".json");
                    File.Copy(DataFile, backup, true);
                    AppendError("Load failed: " + ex);
                }
                catch
                {
                }
                return new AppState();
            }
        }

        private static void Normalize(AppState state)
        {
            if (state.Tasks == null) state.Tasks = new List<TaskItem>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            List<TaskItem> clean = new List<TaskItem>();
            foreach (TaskItem t in state.Tasks)
            {
                if (t == null) continue;
                if (string.IsNullOrWhiteSpace(t.Title)) continue;
                t.Title = t.Title.Trim();
                if (t.Title.Length > 80) t.Title = t.Title.Substring(0, 80);
                if (t.Priority < 0 || t.Priority > 2) t.Priority = 1;
                if (t.CreatedAt <= 0) t.CreatedAt = NowMs();
                if (string.IsNullOrEmpty(t.Id) || seen.Contains(t.Id))
                    t.Id = Guid.NewGuid().ToString("N");
                seen.Add(t.Id);
                if (t.Completed && t.CompletedAt <= 0) t.CompletedAt = t.CreatedAt;
                if (!t.Completed) t.CompletedAt = 0;
                clean.Add(t);
            }
            state.Tasks = clean;
        }

        public bool Save(AppState state, out string error)
        {
            error = null;
            string tmp = DataFile + ".tmp";
            try
            {
                Directory.CreateDirectory(DataDir);
                using (FileStream fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    Serializer.WriteObject(fs, state);
                    fs.Flush(true);
                }
                if (File.Exists(DataFile))
                {
                    try
                    {
                        File.Replace(tmp, DataFile, null);
                    }
                    catch
                    {
                        File.Copy(tmp, DataFile, true);
                        File.Delete(tmp);
                    }
                }
                else
                {
                    File.Move(tmp, DataFile);
                }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                try
                {
                    if (File.Exists(tmp)) File.Delete(tmp);
                    AppendError("Save failed: " + ex);
                }
                catch
                {
                }
                return false;
            }
        }

        public void AppendError(string text)
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                File.AppendAllText(
                    ErrorLog,
                    "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + text + Environment.NewLine,
                    Encoding.UTF8);
            }
            catch
            {
            }
        }

        public static long NowMs()
        {
            return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;
        }

        public static DateTime FromMs(long ms)
        {
            return new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMilliseconds(ms).ToLocalTime();
        }
    }
}