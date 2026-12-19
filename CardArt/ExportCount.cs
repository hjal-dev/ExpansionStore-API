using System;
using System.Threading.Tasks;

namespace ExpansionStore.CardArt
{
    public class ExportCount
    {
        public int Exported { get; private set; }

        public int Failed { get; private set; }

        private string _lastError = "";

        public int Next
        {
            get { return Exported + Failed + 1; }
        }

        public string Summary
        {
            get { return (Failed > 0 ? ", " + Failed + " failed (last: " + _lastError + ")" : "") + ". See Open folder"; }
        }

        public async Task Try(string name, CardShape shape, Func<Task> export)
        {
            try
            {
                await export();
                Exported++;
            }
            catch (Exception error)
            {
                Fail(name, error.Message);
                CardArtPlugin.Log.LogWarning("export failed for " + name + " as " + shape + ": " + error);
            }
        }

        public void Fail(string name, string problem)
        {
            Failed++;
            _lastError = name + ": " + problem;
        }
    }
}
