using UnityEngine;

public class GrassGenerator : MonoBehaviour
{
    [Header("Grass Density Settings")]
    [Tooltip("Toplam kaç tane çim yapraðý oluþturulacak (performans etkiler)")]
    [SerializeField] private int grassBlades = 10000; // 1024'ten 10000'e çýkarýldý

    [Tooltip("Her çim yapraðýnýn kaç vertex'ten oluþacaðý (detay seviyesi)")]
    [SerializeField] private int grassBladeVertices = 15;
    [SerializeField] private int grassBladeVertices_low = 3;

    [Header("Grid Distribution")]
    [Tooltip("X ekseninde kaç satýr çim yapraðý olacak")]
    [SerializeField] private int numGrassX = 100; // 32'den 100'e çýkarýldý

    [Tooltip("Z ekseninde kaç sütun çim yapraðý olacak")]
    [SerializeField] private int numGrassZ = 100; // 32'den 100'e çýkarýldý (isim düzeltildi)

    [Header("Patch Size")]
    [Tooltip("Çim alanýnýn boyutu (Unity units)")]
    [SerializeField] private float grassPatchSize = 50f; // 10'dan 50'ye çýkarýldý

    [Tooltip("Çim alanýnýn merkez pozisyonu")]
    [SerializeField] private Vector3 patchCenter = Vector3.zero;

    [Header("Grass Appearance")]
    [SerializeField] private Material grassMaterial;

    [Range(0f, 1f)]
    [Tooltip("Çim yapraklarýnýn ne kadar eðik olacaðý")]
    [SerializeField] private float bendAmount = 0.45f;

    [Header("Randomization")]
    [Tooltip("Çim yapraklarýnýn pozisyon rastgeleliði")]
    [SerializeField] private Vector2 positionRandomness = new Vector2(-0.5f, 0.5f); // Artýrýldý

    [Tooltip("Çim yapraklarýnýn ölçek rastgeleliði (min, max)")]
    [SerializeField] private Vector2 scaleRandomnessXZ = new Vector2(0.8f, 1.2f);

    [Tooltip("Çim yapraklarýnýn yükseklik rastgeleliði (min, max)")]
    [SerializeField] private Vector2 scaleRandomnessY = new Vector2(0.8f, 1.5f);

    [Header("Performance")]
    [Tooltip("Tek seferde kaç instance render edilecek (max 1023)")]
    [SerializeField] private int maxInstancesPerBatch = 1023;

    private Mesh grassBladeMesh;
    private Matrix4x4[] matrices;
    private MaterialPropertyBlock propertyBlock;
    private Material instancedMaterial;

    void Start()
    {
        if (grassMaterial != null)
        {
            instancedMaterial = new Material(grassMaterial);
            instancedMaterial.enableInstancing = true;
        }
        else
        {
            Debug.LogError("Grass Material atanmamýþ!");
            return;
        }

        grassBladeMesh = CreateSingleGrassBlade();
        CreateInstanceMatrices();
        propertyBlock = new MaterialPropertyBlock();

        Debug.Log($"Toplam {matrices.Length} çim yapraðý oluþturuldu, {grassPatchSize}x{grassPatchSize} alan boyutu");
    }

    void Update()
    {
        if (instancedMaterial == null || grassBladeMesh == null || matrices == null) return;

        instancedMaterial.SetFloat("_BendAmount", bendAmount);

        // Eðer çok fazla instance varsa batch'lere böl
        int totalInstances = matrices.Length;
        int batches = Mathf.CeilToInt((float)totalInstances / maxInstancesPerBatch);

        for (int batch = 0; batch < batches; batch++)
        {
            int startIndex = batch * maxInstancesPerBatch;
            int count = Mathf.Min(maxInstancesPerBatch, totalInstances - startIndex);

            Matrix4x4[] batchMatrices = new Matrix4x4[count];
            System.Array.Copy(matrices, startIndex, batchMatrices, 0, count);

            Graphics.DrawMeshInstanced(
                grassBladeMesh,
                0,
                instancedMaterial,
                batchMatrices,
                count,
                propertyBlock
            );
        }
    }

    Mesh CreateSingleGrassBlade()
    {
        Mesh mesh = new Mesh();
        mesh.name = "GrassBlade";

        Vector3[] vertices = new Vector3[grassBladeVertices];
        float bladeWidth = 0.1f;
        float bladeHeight = 1.0f;

        for (int i = 0; i < grassBladeVertices; i++)
        {
            float t = i / (float)(grassBladeVertices - 1);
            float width = bladeWidth * (1.0f - t);

            vertices[i] = new Vector3(
                (i % 2 == 0 ? -width : width) * 0.5f,
                t * bladeHeight,
                0
            );
        }

        mesh.vertices = vertices;
        mesh.SetIndices(CreateIndexBuffer(), MeshTopology.Triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        return mesh;
    }

    int[] CreateIndexBuffer()
    {
        int[] indices = new int[(grassBladeVertices - 2) * 3];
        int index = 0;

        for (int i = 0; i < grassBladeVertices - 2; i++)
        {
            if (i % 2 == 0)
            {
                indices[index++] = i;
                indices[index++] = i + 1;
                indices[index++] = i + 2;
            }
            else
            {
                indices[index++] = i + 1;
                indices[index++] = i;
                indices[index++] = i + 2;
            }
        }

        return indices;
    }

    void CreateInstanceMatrices()
    {
        matrices = new Matrix4x4[grassBlades];

        float cellSizeX = grassPatchSize / numGrassX;
        float cellSizeZ = grassPatchSize / numGrassZ;

        int index = 0;
        for (int i = 0; i < numGrassX; ++i)
        {
            for (int j = 0; j < numGrassZ; ++j)
            {
                if (index >= grassBlades) break;

                // Grid pozisyonu (-0.5 ile 0.5 arasý normalize et)
                float normalizedX = (i / (float)numGrassX) - 0.5f;
                float normalizedZ = (j / (float)numGrassZ) - 0.5f;

                Vector3 position = new Vector3(
                    normalizedX * grassPatchSize + Random.Range(positionRandomness.x, positionRandomness.y),
                    0,
                    normalizedZ * grassPatchSize + Random.Range(positionRandomness.x, positionRandomness.y)
                ) + patchCenter;

                Quaternion rotation = Quaternion.Euler(0, Random.Range(0, 360), 0);
                Vector3 scale = new Vector3(
                    Random.Range(scaleRandomnessXZ.x, scaleRandomnessXZ.y),
                    Random.Range(scaleRandomnessY.x, scaleRandomnessY.y),
                    Random.Range(scaleRandomnessXZ.x, scaleRandomnessXZ.y)
                );

                matrices[index] = Matrix4x4.TRS(position, rotation, scale);
                index++;
            }
        }

        Debug.Log($"Oluþturulan instance sayýsý: {index}");
    }

    void OnDestroy()
    {
        if (grassBladeMesh != null)
        {
            Destroy(grassBladeMesh);
        }
        if (instancedMaterial != null)
        {
            Destroy(instancedMaterial);
        }
    }

    void OnValidate()
    {
        grassBlades = Mathf.Max(1, grassBlades);
        grassBladeVertices = Mathf.Max(3, grassBladeVertices);
        numGrassX = Mathf.Max(1, numGrassX);
        numGrassZ = Mathf.Max(1, numGrassZ);
        grassPatchSize = Mathf.Max(0.1f, grassPatchSize);
        maxInstancesPerBatch = Mathf.Clamp(maxInstancesPerBatch, 1, 1023);
    }

    void OnDrawGizmosSelected()
    {
        // Çim alanýný yeþil çerçeve ile göster
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(
            patchCenter,
            new Vector3(grassPatchSize, 0.1f, grassPatchSize)
        );

        // Köþeleri iþaretle
        Gizmos.color = Color.yellow;
        float halfSize = grassPatchSize * 0.5f;
        Gizmos.DrawSphere(patchCenter + new Vector3(-halfSize, 0, -halfSize), 0.5f);
        Gizmos.DrawSphere(patchCenter + new Vector3(halfSize, 0, -halfSize), 0.5f);
        Gizmos.DrawSphere(patchCenter + new Vector3(-halfSize, 0, halfSize), 0.5f);
        Gizmos.DrawSphere(patchCenter + new Vector3(halfSize, 0, halfSize), 0.5f);
    }
}
