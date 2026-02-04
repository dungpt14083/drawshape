using UnityEngine;
using System.Collections.Generic;

public static class Triangulator
{
    public static int[] Triangulate(List<Vector2> points)
    {
        List<int> indices = new List<int>();
        int n = points.Count;

        if (n < 3)
            return indices.ToArray();

        List<int> vertexIndices = new List<int>();
        for (int i = 0; i < n; i++)
            vertexIndices.Add(i);

        int totalTriangles = n - 2;
        int triCount = 0;

        while (vertexIndices.Count > 3 && triCount < totalTriangles)
        {
            bool earFound = false;

            for (int i = 0; i < vertexIndices.Count; i++)
            {
                int prev = vertexIndices[(i - 1 + vertexIndices.Count) % vertexIndices.Count];
                int curr = vertexIndices[i];
                int next = vertexIndices[(i + 1) % vertexIndices.Count];

                Vector2 a = points[prev];
                Vector2 b = points[curr];
                Vector2 c = points[next];

                if (IsConvex(a, b, c))
                {
                    bool isEar = true;

                    for (int j = 0; j < vertexIndices.Count; j++)
                    {
                        if (j == i || j == (i - 1 + vertexIndices.Count) % vertexIndices.Count ||
                            j == (i + 1) % vertexIndices.Count)
                            continue;

                        Vector2 p = points[vertexIndices[j]];
                        if (IsPointInTriangle(p, a, b, c))
                        {
                            isEar = false;
                            break;
                        }
                    }

                    if (isEar)
                    {
                        indices.Add(prev);
                        indices.Add(curr);
                        indices.Add(next);

                        vertexIndices.RemoveAt(i);
                        triCount++;
                        earFound = true;
                        break;
                    }
                }
            }

            if (!earFound)
                break;
        }

        if (vertexIndices.Count == 3)
        {
            indices.Add(vertexIndices[0]);
            indices.Add(vertexIndices[1]);
            indices.Add(vertexIndices[2]);
        }

        return indices.ToArray();
    }

    static bool IsConvex(Vector2 a, Vector2 b, Vector2 c)
    {
        return CrossProduct(a, b, c) > 0;
    }

    static float CrossProduct(Vector2 a, Vector2 b, Vector2 c)
    {
        return (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
    }

    static bool IsPointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = CrossProduct(p, a, b);
        float d2 = CrossProduct(p, b, c);
        float d3 = CrossProduct(p, c, a);

        bool hasNeg = (d1 < 0) || (d2 < 0) || (d3 < 0);
        bool hasPos = (d1 > 0) || (d2 > 0) || (d3 > 0);

        return !(hasNeg && hasPos);
    }
}