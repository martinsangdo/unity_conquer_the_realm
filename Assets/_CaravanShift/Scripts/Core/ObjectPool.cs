using System;

namespace CaravanShift
{
    // For short-lived effects: reuse the oldest instance if all slots are occupied.
    public sealed class ObjectPool<T>
    {
        readonly T[] items;
        int next;

        public ObjectPool(int capacity, Func<T> create)
        {
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            items = new T[capacity];
            for (int i = 0; i < capacity; i++) items[i] = create();
        }

        public T Rent()
        {
            T item = items[next];
            next = (next + 1) % items.Length;
            return item;
        }
    }
}
