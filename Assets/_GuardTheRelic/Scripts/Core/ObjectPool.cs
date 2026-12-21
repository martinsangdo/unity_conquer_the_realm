namespace GuardTheRelic
{
    public abstract class PooledItem
    {
        public bool Active { get; internal set; }
    }

    // Never recycle a live actor. The wave spawner waits if all slots are occupied.
    public sealed class ObjectPool<T> where T : PooledItem, new()
    {
        public readonly T[] Items;
        public ObjectPool(int count)
        {
            Items = new T[count];
            for (int i = 0; i < count; i++) Items[i] = new T();
        }
        public T Rent()
        {
            foreach (var item in Items)
            {
                if (item.Active) continue;
                item.Active = true;
                return item;
            }
            return null;
        }
        public void Clear()
        {
            foreach (var item in Items) item.Active = false;
        }
    }
}
