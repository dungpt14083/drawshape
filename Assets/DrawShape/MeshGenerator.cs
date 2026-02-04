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

    // Generate a circular (tube) mesh along the provided polyline points.
    // radius: tube radius
    // radialSegments: number of vertices around the ring (8-24 recommended)
    // capEnds: whether to add simple fan caps at the ends
    public static Mesh GenerateTubeMesh(List<Vector3> points, float radius, int radialSegments = 12, bool capEnds = true)
    {
        Mesh mesh = new Mesh();
        if (points == null || points.Count == 0)
            return mesh;

        // If single point, make a flat disc
        if (points.Count == 1)
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            List<Vector3> norms = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();

            // Build ring in XZ plane
            for (int r = 0; r < radialSegments; r++)
            {
                float angle = (r / (float)radialSegments) * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                verts.Add(points[0] + dir * radius);
                norms.Add(dir);
                uvs.Add(new Vector2(r / (float)radialSegments, 0f));
            }
            // center
            verts.Add(points[0]);
            norms.Add(Vector3.up);
            uvs.Add(new Vector2(0.5f, 0.5f));

            int centerIndex = verts.Count - 1;
            for (int r = 0; r < radialSegments; r++)
            {
                int next = (r + 1) % radialSegments;
                tris.Add(centerIndex);
                tris.Add(next);
                tris.Add(r);
            }

            mesh.vertices = verts.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.normals = norms.ToArray();
            mesh.uv = uvs.ToArray();
            mesh.RecalculateBounds();
            return mesh;
        }

        int count = points.Count;

        // Precompute distances for UVs
        float[] distances = new float[count];
        distances[0] = 0f;
        for (int i = 1; i < count; i++)
            distances[i] = distances[i - 1] + Vector3.Distance(points[i], points[i - 1]);

        // Compute tangents
        Vector3[] tangents = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            if (i == 0)
                tangents[i] = (points[1] - points[0]).normalized;
            else if (i == count - 1)
                tangents[i] = (points[count - 1] - points[count - 2]).normalized;
            else
            {
                Vector3 a = (points[i] - points[i - 1]).normalized;
                Vector3 b = (points[i + 1] - points[i]).normalized;
                Vector3 sum = a + b;
                if (sum.sqrMagnitude < 1e-6f)
                    tangents[i] = b; // sharp corner fallback
                else
                    tangents[i] = sum.normalized;
            }
        }

        // Build frames using parallel transport
        Vector3[] normals = new Vector3[count];
        Vector3[] binormals = new Vector3[count];

        // initial normal: pick an arbitrary up that's not parallel to tangent
        Vector3 arbitraryUp = Vector3.up;
        if (Mathf.Abs(Vector3.Dot(arbitraryUp, tangents[0])) > 0.99f)
            arbitraryUp = Vector3.forward;

        normals[0] = Vector3.Cross(tangents[0], arbitraryUp).normalized;
        binormals[0] = Vector3.Cross(tangents[0], normals[0]).normalized;

        for (int i = 1; i < count; i++)
        {
            // transport previous normal to be orthogonal to new tangent
            Vector3 prevN = normals[i - 1];
            Vector3 t = tangents[i];
            // project prevN onto plane perpendicular to t
            Vector3 proj = prevN - Vector3.Dot(prevN, t) * t;
            if (proj.sqrMagnitude < 1e-6f)
            {
                // fallback if projection fails
                if (Mathf.Abs(Vector3.Dot(Vector3.up, t)) < 0.99f)
                    proj = Vector3.Cross(t, Vector3.up).normalized;
                else
                    proj = Vector3.Cross(t, Vector3.forward).normalized;
            }
            normals[i] = proj.normalized;
            binormals[i] = Vector3.Cross(t, normals[i]).normalized;
        }

        // Build vertices, normals, uvs
        List<Vector3> vertsList = new List<Vector3>(count * radialSegments + (capEnds ? 2 : 0));
        List<Vector3> normsList = new List<Vector3>(count * radialSegments + (capEnds ? 2 : 0));
        List<Vector2> uvList = new List<Vector2>(count * radialSegments + (capEnds ? 2 : 0));
        List<int> trisList = new List<int>((count - 1) * radialSegments * 6 + (capEnds ? radialSegments * 6 : 0));

        for (int i = 0; i < count; i++)
        {
            Vector3 p = points[i];
            for (int r = 0; r < radialSegments; r++)
            {
                float angle = (r / (float)radialSegments) * Mathf.PI * 2f;
                float ca = Mathf.Cos(angle);
                float sa = Mathf.Sin(angle);
                Vector3 offset = normals[i] * ca + binormals[i] * sa;
                vertsList.Add(p + offset * radius);
                normsList.Add(offset.normalized);
                uvList.Add(new Vector2(distances[i], r / (float)radialSegments));
            }
        }

        // Stitch rings
        for (int i = 0; i < count - 1; i++)
        {
            int baseA = i * radialSegments;
            int baseB = (i + 1) * radialSegments;
            for (int r = 0; r < radialSegments; r++)
            {
                int next = (r + 1) % radialSegments;
                int a = baseA + r;
                int b = baseB + r;
                int c = baseB + next;
                int d = baseA + next;

                trisList.Add(a);
                trisList.Add(b);
                trisList.Add(c);

                trisList.Add(a);
                trisList.Add(c);
                trisList.Add(d);
            }
        }

        // Caps (simple fans)
        if (capEnds)
        {
            int startCenter = vertsList.Count;
            vertsList.Add(points[0]);
            normsList.Add(-tangents[0]);
            uvList.Add(new Vector2(0.5f, 0.5f));

            for (int r = 0; r < radialSegments; r++)
            {
                int next = (r + 1) % radialSegments;
                // triangle: center, ring[next], ring[r] -> so normal points opposite to tangent[0]
                trisList.Add(startCenter);
                trisList.Add(next);
                trisList.Add(r);
            }

            int endCenter = vertsList.Count;
            vertsList.Add(points[count - 1]);
            normsList.Add(tangents[count - 1]);
            uvList.Add(new Vector2(0.5f, 0.5f));

            int baseEnd = (count - 1) * radialSegments;
            for (int r = 0; r < radialSegments; r++)
            {
                int next = (r + 1) % radialSegments;
                // triangle: center, endRing[r], endRing[next] -> normal points along tangent[end]
                trisList.Add(endCenter);
                trisList.Add(baseEnd + r);
                trisList.Add(baseEnd + next);
            }
        }

        mesh.vertices = vertsList.ToArray();
        mesh.triangles = trisList.ToArray();
        mesh.normals = normsList.ToArray();
        mesh.uv = uvList.ToArray();
        mesh.RecalculateBounds();

        return mesh;
    }
}

