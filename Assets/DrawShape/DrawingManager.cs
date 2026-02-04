using UnityEngine;
using System.Collections.Generic;

public class DrawingManager : MonoBehaviour
{
    [SerializeField] private Material meshMaterial;
    [SerializeField] private float minPointDistance = 0.2f;
    [SerializeField] private float meshWidth = 0.1f;

    private Camera mainCamera;
    private List<Vector3> currentPoints = new List<Vector3>();
    private bool isDrawing;
    private MeshFilter previewMeshFilter;
    private MeshRenderer previewMeshRenderer;

    void Start()
    {
        mainCamera = Camera.main;
        if (meshMaterial == null)
        {
            meshMaterial = new Material(Shader.Find("Standard"));
            meshMaterial.color = new Color(0.2f, 0.6f, 1f);
        }
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            StartDrawing();
        }

        if (Input.GetMouseButton(0) && isDrawing)
        {
            ContinueDrawing();
        }

        if (Input.GetMouseButtonUp(0) && isDrawing)
        {
            FinishDrawing();
        }
    }

    void StartDrawing()
    {
        isDrawing = true;
        currentPoints.Clear();
        GameObject previewObj = new GameObject("PreviewMesh");
        previewMeshFilter = previewObj.AddComponent<MeshFilter>();
        previewMeshRenderer = previewObj.AddComponent<MeshRenderer>();
        previewMeshRenderer.material = meshMaterial;
        MeshGenerator.strokeWidth = meshWidth;
        previewMeshFilter.mesh = new Mesh();
    }

    void ContinueDrawing()
    {
        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        Plane groundPlane = new Plane(Vector3.up, Vector3.zero);

        if (groundPlane.Raycast(ray, out float distance))
        {
            Vector3 hitPoint = ray.GetPoint(distance);

            if (currentPoints.Count == 0 || Vector3.Distance(hitPoint, currentPoints[currentPoints.Count - 1]) >= minPointDistance)
            {
                currentPoints.Add(hitPoint);
                Mesh mesh = MeshGenerator.GeneratePathMesh(currentPoints, MeshGenerator.strokeWidth);
                previewMeshFilter.mesh = mesh;
            }
        }
    }

    void FinishDrawing()
    {
        isDrawing = false;
        if (previewMeshFilter != null)
        {
            Mesh finalMesh = previewMeshFilter.mesh;
            MeshCollider meshCollider = previewMeshFilter.gameObject.AddComponent<MeshCollider>();
            meshCollider.convex = true;
            meshCollider.sharedMesh = finalMesh;
            Rigidbody rb = previewMeshFilter.gameObject.AddComponent<Rigidbody>();
            rb.mass = 1f;
            previewMeshFilter = null;
            previewMeshRenderer = null;
        }
        currentPoints.Clear();
    }
}