using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

[System.Serializable]
public struct CardStats : INetworkSerializable
{
    [SerializeField] private List<EnumsContainer.StatType> keys;
    [SerializeField] private List<float> values;

    private Dictionary<EnumsContainer.StatType, float> _cache;

    //Dont remove this it look like useless but its is helping to update Stats
    private int dirtyCounter;
    public void Initialize()
    {
        if (keys == null) keys = new List<EnumsContainer.StatType>();
        if (values == null) values = new List<float>();
        if (_cache == null) _cache = new Dictionary<EnumsContainer.StatType, float>();
        SyncCache();
    }
    public int GetAllStatsCount()
    {
        EnsureInitialized();
        return _cache.Count;
    }


    private void EnsureInitialized()
    {
        if (keys == null) keys = new List<EnumsContainer.StatType>();
        if (values == null) values = new List<float>();
        if (_cache == null) _cache = new Dictionary<EnumsContainer.StatType, float>();
    }

    private void SyncCache()
    {
        _cache.Clear();
        for (int i = 0; i < Mathf.Min(keys.Count, values.Count); i++)
            _cache[keys[i]] = values[i];
    }

    private void SyncLists()
    {
        keys.Clear();
        values.Clear();
        foreach (var kvp in _cache)
        {
            keys.Add(kvp.Key);
            values.Add(kvp.Value);
        }
    }

    public float Get(EnumsContainer.StatType stat)
    {
        EnsureInitialized();
        return _cache.TryGetValue(stat, out float value) ? value : 0f;
    }

    public void Set(EnumsContainer.StatType stat, float value)
    {
        EnsureInitialized();
        _cache[stat] = value;
        SyncLists();
    }

    public void Add(EnumsContainer.StatType stat, float value)
    {
        Set(stat, Get(stat) + value);
    }

    public bool TryGet(EnumsContainer.StatType stat, out float value)
    {
        EnsureInitialized();
        return _cache.TryGetValue(stat, out value);
    }

    public void Modify(EnumsContainer.StatType stat, float delta, float minValue = 0f, float maxValue = float.MaxValue)
    {
        EnsureInitialized();
        float currentValue = Get(stat);
        float newValue = Mathf.Clamp(currentValue + delta, minValue, maxValue);
        _cache[stat] = newValue;
        SyncLists();
    }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        EnsureInitialized();

        int count = _cache.Count;
        serializer.SerializeValue(ref count);

        if (serializer.IsWriter)
        {
            foreach (var kvp in _cache)
            {
                EnumsContainer.StatType key = kvp.Key;
                float val = kvp.Value;
                serializer.SerializeValue(ref key);
                serializer.SerializeValue(ref val);
            }
        }
        else
        {
            _cache.Clear();
            for (int i = 0; i < count; i++)
            {
                EnumsContainer.StatType key = default;
                float val = 0f;
                serializer.SerializeValue(ref key);
                serializer.SerializeValue(ref val);
                _cache[key] = val;
            }
            SyncLists();
        }
    }

    // ✅ Added so Netcode can detect changes correctly
    public override bool Equals(object obj)
    {
        if (obj is not CardStats other)
            return false;

        if (keys == null || values == null || other.keys == null || other.values == null)
            return false;

        if (keys.Count != other.keys.Count)
            return false;

        for (int i = 0; i < keys.Count; i++)
        {
            if (keys[i] != other.keys[i] || !Mathf.Approximately(values[i], other.values[i]))
                return false;
        }
        return true;
    }

    public override int GetHashCode()
    {
        int hash = 17;
        for (int i = 0; i < keys.Count; i++)
        {
            hash = hash * 31 + keys[i].GetHashCode();
            hash = hash * 31 + values[i].GetHashCode();
        }
        return hash;
    }
    // ✅ Call this whenever stats are modified to force sync
    public void MarkDirty()
    {
        dirtyCounter++;
    }
    public void ShowStats()
    {
        string temp = "";
        foreach (var item in _cache)
        {

            Debug.Log(item.Key + ": " + item.Value);
        }
        Debug.Log(temp);
        Debug.Log(GetAllStatsCount());
    }
}
