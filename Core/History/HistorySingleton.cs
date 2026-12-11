namespace Core.History;

using Core.Services;
using Core.Singleton;
using Core.Utility;

public class HistorySingleton : Singleton<HistorySingleton>, ISingletonStore<ImageMetadata>
{
    public ushort MaxEntries { get; } = ushort.MaxValue;
    public HistoryModel Model { get; } = new HistoryModel();
    private List<ImageMetadata> _entries = new();

    public HistorySingleton()
    {
        Setup();
    }

    protected override void Setup()
    {
        _entries = Model.ExecuteSelect("SelectAllEncryptionHistory");
    }

    public IReadOnlyList<ImageMetadata> Entries
    {
        get
        {
            lock (_lock)
            {
                return _entries.ToList();
            }
        }
    }

    public bool Add(ImageMetadata entry)
    {
        lock (_lock)
        {
            bool entryExists = _entries.Any(e => e.ImageHash == entry.ImageHash);
            if (entryExists)
            {
                return false;
            }

            Model.ExecuteInsert("InsertEncryptionHistory", entry);
            _entries.Insert(0, entry);
            if (_entries.Count > MaxEntries)
            {
                _entries.RemoveAt(_entries.Count - 1);
            }
        }
        return true;
    }

    public bool Remove(string hash)
    {
        lock (_lock)
        {
            bool removed = Model.ExecuteDelete("DeleteEncryptionHistory", hash);
            if (removed)
            {
                _entries.RemoveAll(e => e.ImageHash == hash);
            }
            return removed;
        }
    }

    public bool Clear()
    {
        lock (_lock)
        {
            Model.ExecuteDeleteAll();
            _entries.Clear();
        }
        return true;
    }
}
