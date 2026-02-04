using UnityEngine;
using System.Collections.Generic;

public static class MeshGenerator
{
    public static float strokeWidth = 0.1f;

    public static Mesh GeneratePathMesh(List<Vector3> points, float width)
    {
        Mesh mesh = new Mesh();

        if (points == null || points.Count < 2)
            return mesh;

        int count = points.Count;
        List<Vector3> vertices = new List<Vector3>(count * 2);
        List<int> triangles = new List<int>((count - 1) * 6);
        List<Vector3> normals = new List<Vector3>(count * 2);
        List<Vector2> uvs = new List<Vector2>(count * 2);

        float[] distances = new float[count];
        distances[0] = 0f;
        for (int i = 1; i < count; i++)
        {
            distances[i] = distances[i - 1] + Vector3.Distance(points[i], points[i - 1]);
        }

        for (int i = 0; i < count; i++)
        {
            Vector3 p = points[i];
            Vector3 dir;
            if (i == 0)
                dir = (points[i + 1] - points[i]).normalized;
            else if (i == count - 1)
                dir = (points[i] - points[i - 1]).normalized;
            else
                dir = ((points[i + 1] - points[i]).normalized + (points[i] - points[i - 1]).normalized).normalized;

            Vector3 perpendicular = Vector3.Cross(Vector3.up, dir).normalized;

            Vector3 left = p - perpendicular * width * 0.5f;
            Vector3 right = p + perpendicular * width * 0.5f;

            vertices.Add(left);
            vertices.Add(right);

            normals.Add(Vector3.up);
            normals.Add(Vector3.up);

            float u = distances[i];
            uvs.Add(new Vector2(u, 0f));
            uvs.Add(new Vector2(u, 1f));

            if (i < count - 1)
            {
                int baseIndex = i * 2;
                triangles.Add(baseIndex);
                triangles.Add(baseIndex + 2);
                triangles.Add(baseIndex + 1);

                triangles.Add(baseIndex + 1);
                triangles.Add(baseIndex + 2);
                triangles.Add(baseIndex + 3);
            }
        }

        mesh.vertices = vertices.ToArray();
        mesh.triangles = triangles.ToArray();
        mesh.normals = normals.ToArray();
        mesh.uv = uvs.ToArray();
        mesh.RecalculateBounds();

        return mesh;
    }
}