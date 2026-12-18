using System.Collections.Generic;

public class MinPriorityQueue<T>
{
    private struct Entry
    {
        public T Item;
        public int Priority;

        public Entry(T item, int priority)
        {
            Item = item;
            Priority = priority;
        }
    }

    private readonly List<Entry> heap = new List<Entry>();

    public int Count => heap.Count;

    public void Enqueue(T item, int priority)
    {
        heap.Add(new Entry(item, priority));

        int index = heap.Count - 1;

        while (index > 0)
        {
            int parent = (index - 1) / 2;

            if (heap[parent].Priority <= heap[index].Priority)
                break;

            Swap(parent, index);
            index = parent;
        }
    }

    public bool TryDequeue(out T item, out int priority)
    {
        if (heap.Count == 0)
        {
            item = default(T);
            priority = default(int);
            return false;
        }

        item = heap[0].Item;
        priority = heap[0].Priority;

        int lastIndex = heap.Count - 1;

        heap[0] = heap[lastIndex];
        heap.RemoveAt(lastIndex);

        int index = 0;

        while (true)
        {
            int left = index * 2 + 1;
            int right = index * 2 + 2;
            int smallest = index;

            if (left < heap.Count &&
                heap[left].Priority < heap[smallest].Priority)
            {
                smallest = left;
            }

            if (right < heap.Count &&
                heap[right].Priority < heap[smallest].Priority)
            {
                smallest = right;
            }

            if (smallest == index)
                break;

            Swap(index, smallest);
            index = smallest;
        }

        return true;
    }

    private void Swap(int a, int b)
    {
        Entry temp = heap[a];
        heap[a] = heap[b];
        heap[b] = temp;
    }

    public void Clear()
    {
        heap.Clear();
    }
}