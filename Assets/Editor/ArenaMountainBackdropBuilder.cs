using System.IO;
using UnityEditor;
using UnityEngine;

public static class ArenaMountainBackdropBuilder
{
    [MenuItem("SOTR Tools/Spawn 3D Valley Mountains Around Arena")]
    public static void BuildBackdropMountains()
    {
        const string folderPath = "Assets/GeneratedBackdrop";
        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            AssetDatabase.CreateFolder("Assets", "GeneratedBackdrop");
        }

        // หาจุดกึ่งกลางและระดับความสูงของลานประลองอัตโนมัติ
        Vector3 center = new Vector3(0f, -13f, 0f);
        Terrain terrain = Object.FindFirstObjectByType<Terrain>();
        if (terrain != null)
        {
            Bounds b = terrain.terrainData.bounds;
            center = terrain.transform.position + new Vector3(b.center.x, 0f, b.center.z);
        }

        GameObject existing = GameObject.Find("Arena_Backdrop_Mountains");
        if (existing != null) Object.DestroyImmediate(existing);

        // สร้างรูปทรงหุบเขา 360 องศา (ซ้ายเป็นสันเขาเขียวสูงชัน ขวาเป็นผาหิน ตรงกลางเว้นร่องหุบเขารับแสงแดด)
        int radialSegments = 120;
        int ringCount = 8;
        float innerRadius = 155f;
        float outerRadius = 560f;

        Vector3[] vertices = new Vector3[(radialSegments + 1) * ringCount];
        Vector2[] uvs = new Vector2[vertices.Length];
        int[] grassTris = new int[radialSegments * (ringCount - 1) * 6];
        int triIdx = 0;

        for (int r = 0; r < ringCount; r++)
        {
            float t = r / (float)(ringCount - 1);
            float radius = Mathf.Lerp(innerRadius, outerRadius, Mathf.Pow(t, 1.15f));

            for (int s = 0; s <= radialSegments; s++)
            {
                float u = s / (float)radialSegments;
                float angle = u * Mathf.PI * 2f;

                // สร้างรูปทรงหุบเขา: ยกภูเขาสูงทางซ้ายและขวา แล้วกดร่องหุบเขาด้านหน้า/หลังให้ดูมีมิติ
                float valleyDip = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(angle));
                float ridge1 = Mathf.PerlinNoise(Mathf.Cos(angle) * 1.8f + 3.1f, Mathf.Sin(angle) * 1.8f + 7.4f);
                float ridge2 = Mathf.PerlinNoise(Mathf.Cos(angle) * 4.2f + 12.5f, Mathf.Sin(angle) * 4.2f + 2.3f);
                float sharpPeak = 1f - Mathf.Abs(ridge2 * 2f - 1f);

                float heightProfile = Mathf.Sin(t * Mathf.PI * 0.88f);
                float baseHeight = (ridge1 * 95f + sharpPeak * 65f) * heightProfile * valleyDip;

                // กดขอบในสุดให้จมลงใต้ขอบ Terrain เพื่อไม่ให้เห็นรอยต่อลอยฟ้า
                if (r == 0) baseHeight = -28f;
                else if (r == 1) baseHeight *= 0.25f;

                int idx = r * (radialSegments + 1) + s;
                vertices[idx] = new Vector3(Mathf.Cos(angle) * radius, baseHeight, Mathf.Sin(angle) * radius);
                uvs[idx] = new Vector2(u * 12f, t * 6f);
            }
        }

        for (int r = 0; r < ringCount - 1; r++)
        {
            for (int s = 0; s < radialSegments; s++)
            {
                int current = r * (radialSegments + 1) + s;
                int next = current + radialSegments + 1;

                grassTris[triIdx++] = current;
                grassTris[triIdx++] = current + 1;
                grassTris[triIdx++] = next;

                grassTris[triIdx++] = current + 1;
                grassTris[triIdx++] = next + 1;
                grassTris[triIdx++] = next;
            }
        }

        Mesh mesh = new Mesh { name = "ArenaValleyBackdropMesh" };
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = grassTris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        string meshPath = Path.Combine(folderPath, "ArenaValleyBackdropMesh.asset").Replace("\\", "/");
        AssetDatabase.DeleteAsset(meshPath);
        AssetDatabase.CreateAsset(mesh, meshPath);

        // สร้าง Material URP แท้ที่รองรับ WebGL 100% โทนเขียวมรกตหุบเขาไร้ความเงาพลาสติก
        string matPath = Path.Combine(folderPath, "Mat_ValleyMountain_URP.mat").Replace("\\", "/");
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null) urpLit = Shader.Find("Universal Render Pipeline/Simple Lit");

        if (mat == null)
        {
            mat = new Material(urpLit);
            AssetDatabase.CreateAsset(mat, matPath);
        }
        mat.shader = urpLit;
        mat.SetColor("_BaseColor", new Color(0.20f, 0.33f, 0.23f, 1f)); // เขียวหุบเขาเข้มแบบภาพต้นฉบับ
        mat.SetFloat("_Smoothness", 0.05f);
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();

        GameObject go = new GameObject("Arena_Backdrop_Mountains");
        go.transform.position = center;
        MeshFilter mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = mesh;
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        Selection.activeGameObject = go;
        Debug.Log("สร้างเทือกเขา 3D ล้อมรอบลานประลองเสร็จสมบูรณ์! หมุนแกน Y ของ Arena_Backdrop_Mountains เพื่อเล็งช่องหุบเขาได้เลย");
    }
}