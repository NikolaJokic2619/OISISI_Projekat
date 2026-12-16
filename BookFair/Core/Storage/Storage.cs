using System;
using System.Collections.Generic;
using Core.Interfaces;
using Core.Serialization;
using System.Text;


namespace Core.Storage
{
    public class Storage<T> where T : ISerializable, new()
    {
        private readonly string _fileName;

        private readonly Serializer<T> _serializer = new();

        public Storage(string fileName)
        {
            string dataDirectory = Path.GetFullPath(
                Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Core", "Data"));

            Directory.CreateDirectory(dataDirectory);
            _fileName = Path.Combine(dataDirectory, fileName);
        }

        public List<T> Load()
        {
            if (!File.Exists(_fileName))
            {
                FileStream fs = File.Create(_fileName);
                fs.Close();
            }

            IEnumerable<string> lines = File.ReadLines(_fileName);
            List<T> objects = _serializer.FromCSV(lines);

            return objects;
        }


        public void Save(List<T> objects)
        {
            string tempFile = _fileName + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(tempFile, _serializer.ToCSV(objects));
                File.Move(tempFile, _fileName, overwrite: true);
            }
            finally
            {
                try
                {
                    File.Delete(tempFile);
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

    }
}
