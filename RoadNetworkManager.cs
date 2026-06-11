using System.Collections.Generic;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.Rendering;

public static class RoadNetworkManager
{
    public static HashSet<Vector2> builtRoads = new HashSet<Vector2>();
    public static Dictionary<GameObject, MinHeap<(Vector2, Vector2)>> chunkRoads = new Dictionary<GameObject, MinHeap<(Vector2, Vector2)>>();
    public static System.Random rng;
    public static Vector2[] TryAddBranch(Vector2? fromPos, float? incomingAngle, RoadSettings roadSettings, GameObject terrainChunk, int seed)
    {
        if (rng == null) rng = new System.Random(seed);

        if (builtRoads.Count == 0)
        {
            builtRoads.Add(Vector2.zero);
            return new Vector2[] { Vector2.zero };
        }

        if (fromPos == null || incomingAngle == null) return null;

        // Dead end chance
        if (builtRoads.Count > 1 && (float)rng.NextDouble() < roadSettings.deadEndChance) return null;

        Vector2 from = fromPos.Value;
        float angle = incomingAngle.Value;

        // Bias towards z axis (90 degrees in 2D)
        float targetAngle = 90f;
        float angleChange = (float)(rng.NextDouble() * 2 - 1) * roadSettings.maxTurnAngle;
        float newAngle = Mathf.Lerp(angle + angleChange, targetAngle, roadSettings.directionBias);

        float length = roadSettings.minSegmentLength + (float)rng.NextDouble() * (roadSettings.maxSegmentLength - roadSettings.minSegmentLength);

        Vector2 direction = new Vector2(Mathf.Cos(newAngle * Mathf.Deg2Rad), Mathf.Sin(newAngle * Mathf.Deg2Rad));
        Vector2 nextPos = from + direction * length;

        // Check if too close to existing road
        if (IsNearExistingRoad(nextPos, roadSettings.minRoadDistance, from)) return null;

        List<Vector2> newNodes = new List<Vector2>();
        newNodes.Add(nextPos);

        if ((float)rng.NextDouble() < roadSettings.intersectionChance)
        {
            float leftAngle = newAngle + 90f;
            float rightAngle = newAngle - 90f;
            float backAngle = newAngle + 180f;

            Vector2 leftPos = from + new Vector2(Mathf.Cos(leftAngle * Mathf.Deg2Rad), Mathf.Sin(leftAngle * Mathf.Deg2Rad)) * length;
            Vector2 rightPos = from + new Vector2(Mathf.Cos(rightAngle * Mathf.Deg2Rad), Mathf.Sin(rightAngle * Mathf.Deg2Rad)) * length;
            Vector2 backPos = from + new Vector2(Mathf.Cos(backAngle * Mathf.Deg2Rad), Mathf.Sin(backAngle * Mathf.Deg2Rad)) * length;

            if (!IsNearExistingRoad(leftPos, roadSettings.minRoadDistance, from)) newNodes.Add(leftPos);
            if (!IsNearExistingRoad(rightPos, roadSettings.minRoadDistance, from)) newNodes.Add(rightPos);
            if (!IsNearExistingRoad(backPos, roadSettings.minRoadDistance, from)) newNodes.Add(backPos);
        }
        else if ((float)rng.NextDouble() < roadSettings.forkChance)
        {
            float forkAngle = newAngle + ((float)rng.NextDouble() > 0.5f ? 1 : -1) * roadSettings.forkAngle;
            Vector2 forkDirection = new Vector2(Mathf.Cos(forkAngle * Mathf.Deg2Rad), Mathf.Sin(forkAngle * Mathf.Deg2Rad));
            Vector2 forkPos = from + forkDirection * length;

            if (!IsNearExistingRoad(forkPos, roadSettings.minRoadDistance, from)) newNodes.Add(forkPos);
        }

        if (!chunkRoads.ContainsKey(terrainChunk))
        {
            chunkRoads[terrainChunk] = new MinHeap<(Vector2, Vector2)>();
        }

        foreach (Vector2 node in newNodes)
        {
            var segment = (from, node);
            float priority = ((from + node) / 2f).magnitude;
            chunkRoads[terrainChunk].Enqueue(segment, priority);
            builtRoads.Add(node);
        }

        return newNodes.ToArray();
    }
    static bool IsNearExistingRoad(Vector2 pos, float minDistance, Vector2 from)
    {
        foreach (Vector2 road in builtRoads)
        {
            if (road == from) continue; // skip the node we're branching from
            if (Vector2.Distance(pos, road) < minDistance)
            {
                return true;
            }
        }
        return false;
    }

    public static bool IsEmpty()
    {
        return builtRoads.Count==0;
    }
    public static void AddChunk(GameObject chunk)
    {
        if (!chunkRoads.ContainsKey(chunk))
        {
            chunkRoads.Add(chunk, new MinHeap<(Vector2, Vector2)>());
        }
    }
    public static bool ChunkHasRoads(GameObject chunk)
    {
        return chunkRoads.ContainsKey(chunk);
    }
    public static MinHeap<(Vector2, Vector2)> GetRoadsForChunk(GameObject chunk)
    {
        if (chunkRoads.ContainsKey(chunk))
        {
            return chunkRoads[chunk];
        }
        return new MinHeap<(Vector2, Vector2)>();
    }
    public static void RemoveChunk(GameObject chunk)
    {
        if (chunkRoads.ContainsKey(chunk))
        {
            chunkRoads.Remove(chunk);
        }
    }
}
public class MinHeap<T>
{
    List<(T item, float priority)> heap = new List<(T, float)>();

    public int Count => heap.Count;

    public void Enqueue(T item, float priority)
    {
        heap.Add((item, priority));
        int i = heap.Count - 1;
        while (i > 0)
        {
            int parent = (i - 1) / 2;
            if (heap[parent].priority <= heap[i].priority) break;
            (heap[parent], heap[i]) = (heap[i], heap[parent]);
            i = parent;
        }
    }

    public T Dequeue()
    {
        T result = heap[0].item;
        heap[0] = heap[heap.Count - 1];
        heap.RemoveAt(heap.Count - 1);

        int i = 0;
        while (true)
        {
            int left = 2 * i + 1;
            int right = 2 * i + 2;
            int smallest = i;
            if (left < heap.Count && heap[left].priority < heap[smallest].priority) smallest = left;
            if (right < heap.Count && heap[right].priority < heap[smallest].priority) smallest = right;
            if (smallest == i) break;
            (heap[i], heap[smallest]) = (heap[smallest], heap[i]);
            i = smallest;
        }

        return result;
    }

    public T Peek()
    {
        return heap[0].item;
    }
}