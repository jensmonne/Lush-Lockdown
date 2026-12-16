using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds the look of a tile, as in the sketch: a plate on the circuit (canvas) with a ring that
/// pops out towards the player (rim, spokes and hub). Only the ports the tile has light up:
/// as a bar on the rim of the ring and as a pin on the plate.
/// Everything is built in code, so no custom models are needed.
/// The ring rotates with this object's transform, so the lit ports rotate along with it.
/// </summary>
public class RingVisual : MonoBehaviour
{
    [Header("Shape (units before tileScale, the ring is about 1 wide)")]
    [SerializeField] private float ringRadius = 0.5f;
    [SerializeField] private float tubeRadius = 0.05f;
    [Tooltip("How far the ring pops out in front of the circuit.")]
    [SerializeField] private float popOut = 0.25f;
    [SerializeField] private int spokeCount = 6;
    [SerializeField] private float spokeThickness = 0.025f;
    [SerializeField] private float hubRadius = 0.08f;
    [SerializeField] private float hubLength = 0.12f;

    [Header("Plate on the circuit")]
    [SerializeField] private float plateRadius = 0.38f;
    [SerializeField] private float plateThickness = 0.04f;
    [Tooltip("How far the pins stick out past the plate.")]
    [SerializeField] private float stubLength = 0.2f;
    [SerializeField] private float stubWidth = 0.1f;

    [Header("Port lights on the rim")]
    [Tooltip("Length of the light bar on the rim.")]
    [SerializeField] private float portMarkLength = 0.2f;

    [Header("Colours")]
    [SerializeField] private Color bodyColor = new Color(0.55f, 0.58f, 0.62f);
    [SerializeField] private Color plateColor = new Color(0.14f, 0.16f, 0.2f);
    [SerializeField] private Color portOffColor = new Color(0.12f, 0.14f, 0.17f);
    [SerializeField] private Color idleGlowColor = new Color(0.2f, 0.85f, 0.9f);
    [SerializeField] private Color poweredGlowColor = new Color(1f, 0.9f, 0.2f);
    [SerializeField] private float glowIntensity = 2.5f;

    [Header("Circuit icons (sprites on the canvas)")]
    [Tooltip("Icon with ONE tab (a cap). Set the sprite pivot to the centre of the ring.")]
    [SerializeField] private Sprite capSprite;
    [Tooltip("Icon with two tabs opposite each other (straight).")]
    [SerializeField] private Sprite straightSprite;
    [Tooltip("Icon with two tabs at a right angle (corner).")]
    [SerializeField] private Sprite cornerSprite;
    [Tooltip("Icon with three tabs (T).")]
    [SerializeField] private Sprite tSprite;
    [Tooltip("Icon with four tabs (cross). Also used to work out the scale of all icons.")]
    [SerializeField] private Sprite crossSprite;
    [Tooltip("Which sides have a tab in the sprite AS DRAWN. Used to turn each icon so it matches its tile.")]
    [SerializeField] private PortDirection[] capSpritePorts = { PortDirection.East };
    [SerializeField] private PortDirection[] straightSpritePorts = { PortDirection.West, PortDirection.East };
    [SerializeField] private PortDirection[] cornerSpritePorts = { PortDirection.East, PortDirection.South };
    [SerializeField] private PortDirection[] tSpritePorts = { PortDirection.West, PortDirection.East, PortDirection.South };
    [SerializeField] private PortDirection[] crossSpritePorts = { PortDirection.North, PortDirection.East, PortDirection.South, PortDirection.West };
    [Tooltip("Icon for the START point (the generator uses it when its Start Point Prefab is empty).")]
    [SerializeField] private Sprite startSprite;
    [Tooltip("Icon for the END point (the generator uses it when its End Point Prefab is empty).")]
    [SerializeField] private Sprite endSprite;
    [Tooltip("Width of the start and end icon in units (before tileScale).")]
    [SerializeField] private float startEndIconWidth = 1.25f;
    [Tooltip("Width of the cross icon in units (before tileScale). All other icons get the same scale.")]
    [SerializeField] private float iconWidth = 1.4f;
    [SerializeField] private Color iconIdleColor = new Color(0.55f, 0.6f, 0.55f);
    [SerializeField] private Color iconPoweredColor = Color.white;
    [Tooltip("Distance in front of the canvas (negative = towards the player).")]
    [SerializeField] private float iconZ = -0.01f;

    [Header("Your own models (optional, leave empty to use the built-in shapes)")]
    [Tooltip("Rim/spokes/hub model. Replaces the built-in ring. Pivot in the centre, facing the player (-Z).")]
    [SerializeField] private GameObject ringModelPrefab;

    private const string ContainerName = "RingVisualParts";

    private Material bodyMat;
    private Material plateMat;
    private Material portOffMat;
    private Material glowMat;
    private Transform container;
    private SpriteRenderer iconRenderer;

    public Sprite StartSprite => startSprite;
    public Sprite EndSprite => endSprite;
    public float StartEndIconWidth => startEndIconWidth;

    /// <summary>Builds (or rebuilds) the look for the given shape in its default orientation (step 0).</summary>
    public void Build(TileShape shape)
    {
        Material template = FindTemplateMaterial();

        // Switch off the old bare sphere (or whatever mesh the prefab had)
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            r.enabled = false;
        }

        Transform old = transform.Find(ContainerName);
        if (old != null) Destroy(old.gameObject);

        container = new GameObject(ContainerName).transform;
        container.SetParent(transform, false);
        iconRenderer = null;

        bodyMat = MakeMaterial(template, bodyColor, 0f, 0.8f, 0.55f);
        plateMat = MakeMaterial(template, plateColor, 0f, 0.3f, 0.3f);
        portOffMat = MakeMaterial(template, portOffColor, 0f, 0.2f, 0.4f);
        glowMat = MakeMaterial(template, idleGlowColor, glowIntensity, 0f, 0.5f);

        HashSet<PortDirection> ports = new HashSet<PortDirection>(CircuitTileModel.BasePorts(shape));
        float frontZ = -popOut; // towards the player is -Z

        if (ringModelPrefab != null)
        {
            SpawnModel(ringModelPrefab, "RingModel", new Vector3(0f, 0f, frontZ));
        }
        else
        {
            BuildRim(frontZ);
            BuildSpokesAndHub(frontZ);
        }
        bool usedIcon = BuildIcon(shape);
        if (!usedIcon) BuildPlate();

        foreach (PortDirection dir in CircuitTileModel.AllDirections)
        {
            bool active = ports.Contains(dir);

            BuildPortMark(dir, active, frontZ);
            if (active && !usedIcon) BuildStub(dir); // the icon already has its tabs
        }

        SetPowered(false);
    }

    /// <summary>Colours the lights: cyan while there is no power, yellow when powered.</summary>
    public void SetPowered(bool powered)
    {
        Color c = powered ? poweredGlowColor : idleGlowColor;

        if (iconRenderer != null) iconRenderer.color = powered ? iconPoweredColor : iconIdleColor;

        if (glowMat != null)
        {
            SetColor(glowMat, c);
            if (glowMat.HasProperty("_EmissionColor"))
            {
                glowMat.EnableKeyword("_EMISSION");
                glowMat.SetColor("_EmissionColor", c * glowIntensity);
            }
        }
    }

    // ---------- Parts ----------

    private void BuildRim(float z)
    {
        GameObject rim = new GameObject("Rim");
        rim.transform.SetParent(container, false);
        rim.transform.localPosition = new Vector3(0f, 0f, z);

        rim.AddComponent<MeshFilter>().sharedMesh = CreateTorusMesh(ringRadius, tubeRadius, 48, 12);
        rim.AddComponent<MeshRenderer>().sharedMaterial = bodyMat;
    }

    private void BuildSpokesAndHub(float z)
    {
        float length = ringRadius - tubeRadius * 0.5f;

        for (int i = 0; i < spokeCount; i++)
        {
            float angle = 20f + i * 360f / Mathf.Max(1, spokeCount);
            Vector3 dir = new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad), 0f);

            GameObject spoke = CreatePart(PrimitiveType.Cube, "Spoke_" + i, bodyMat);
            spoke.transform.localPosition = dir * (length * 0.5f) + new Vector3(0f, 0f, z);
            spoke.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            spoke.transform.localScale = new Vector3(length, spokeThickness, spokeThickness);
        }

        // Hub: a cylinder along the Z axis
        GameObject hub = CreatePart(PrimitiveType.Cylinder, "Hub", bodyMat);
        hub.transform.localPosition = new Vector3(0f, 0f, z);
        hub.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        hub.transform.localScale = new Vector3(hubRadius * 2f, hubLength * 0.5f, hubRadius * 2f);
    }

    // The circuit icon (sprite) on the canvas, turned so its tabs match the tile's ports
    private bool BuildIcon(TileShape shape)
    {
        Sprite sprite;
        PortDirection[] drawn;
        switch (shape)
        {
            case TileShape.Cap: sprite = capSprite; drawn = capSpritePorts; break;
            case TileShape.Straight: sprite = straightSprite; drawn = straightSpritePorts; break;
            case TileShape.Corner: sprite = cornerSprite; drawn = cornerSpritePorts; break;
            case TileShape.T: sprite = tSprite; drawn = tSpritePorts; break;
            default: sprite = crossSprite; drawn = crossSpritePorts; break;
        }
        if (sprite == null) return false;

        GameObject go = new GameObject("CircuitIcon");
        go.transform.SetParent(container, false);
        go.transform.localPosition = new Vector3(0f, 0f, iconZ);
        go.transform.localRotation = Quaternion.Euler(0f, 0f, AlignStep(drawn, shape) * 90f);

        float reference = crossSprite != null ? crossSprite.bounds.size.x : sprite.bounds.size.x;
        float scale = iconWidth / Mathf.Max(0.0001f, reference);
        go.transform.localScale = new Vector3(scale, scale, 1f);

        iconRenderer = go.AddComponent<SpriteRenderer>();
        iconRenderer.sprite = sprite;
        iconRenderer.color = iconIdleColor;
        return true;
    }

    // How many quarter turns (counter-clockwise) turn the drawn tabs into the shape's default ports
    private int AlignStep(PortDirection[] drawn, TileShape shape)
    {
        List<PortDirection> target = CircuitTileModel.BasePorts(shape);

        for (int step = 0; step < 4; step++)
        {
            if (drawn.Length != target.Count) break;

            bool matches = true;
            foreach (PortDirection d in drawn)
            {
                if (!target.Contains(CircuitTileModel.RotatePort(d, step))) { matches = false; break; }
            }
            if (matches) return step;
        }

        Debug.LogWarning($"[RingVisual] The tabs listed for the {shape} icon do not match a {shape} tile. Check the 'Sprite Ports' lists.", this);
        return 0;
    }

    private void BuildPlate()
    {
        GameObject plate = CreatePart(PrimitiveType.Cylinder, "Plate", plateMat);
        plate.transform.localPosition = new Vector3(0f, 0f, -plateThickness * 0.5f);
        plate.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        plate.transform.localScale = new Vector3(plateRadius * 2f, plateThickness * 0.5f, plateRadius * 2f);
    }

    // Light bar on the rim of the ring (dark if the tile does not have that port)
    private void BuildPortMark(PortDirection dir, bool active, float z)
    {
        float angle = AngleOf(dir);
        Vector3 pos = DirectionVector(dir) * ringRadius + new Vector3(0f, 0f, z);

        GameObject mark = CreatePart(PrimitiveType.Cube, "PortMark_" + dir, active ? glowMat : portOffMat);
        mark.transform.localPosition = pos;
        mark.transform.localRotation = Quaternion.Euler(0f, 0f, angle - 90f); // long side along the rim
        float t = tubeRadius * 2.6f;
        mark.transform.localScale = new Vector3(portMarkLength, t, t);
    }

    // Pin sticking out of the plate on the circuit, only for ports the tile has
    private void BuildStub(PortDirection dir)
    {
        Vector3 d = DirectionVector(dir);
        float center = plateRadius + stubLength * 0.5f - 0.02f;

        GameObject stub = CreatePart(PrimitiveType.Cube, "Stub_" + dir, glowMat);
        stub.transform.localPosition = d * center + new Vector3(0f, 0f, -plateThickness * 0.5f);

        bool vertical = dir == PortDirection.North || dir == PortDirection.South;
        stub.transform.localScale = vertical
            ? new Vector3(stubWidth, stubLength, plateThickness * 1.2f)
            : new Vector3(stubLength, stubWidth, plateThickness * 1.2f);
    }

    // ---------- Helpers ----------

    // Places your own ring model (made facing the player, pivot in the centre)
    private void SpawnModel(GameObject prefab, string partName, Vector3 localPos)
    {
        GameObject go = Instantiate(prefab, container);
        go.name = partName;
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.identity;

        // No colliders: the ring is grabbed through the collider on the prefab
        foreach (Collider col in go.GetComponentsInChildren<Collider>())
        {
            col.enabled = false;
            Destroy(col);
        }
    }

    private GameObject CreatePart(PrimitiveType type, string partName, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = partName;

        // No collider of its own: the ring is grabbed through the collider on the prefab
        Collider col = go.GetComponent<Collider>();
        if (col != null)
        {
            col.enabled = false;
            Destroy(col);
        }

        go.transform.SetParent(container, false);
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    private bool IsMine(Transform t)
    {
        return container != null && t.IsChildOf(container);
    }

    private static Vector3 DirectionVector(PortDirection dir)
    {
        switch (dir)
        {
            case PortDirection.North: return Vector3.up;
            case PortDirection.East: return Vector3.right;
            case PortDirection.South: return Vector3.down;
            default: return Vector3.left;
        }
    }

    private static float AngleOf(PortDirection dir)
    {
        switch (dir)
        {
            case PortDirection.East: return 0f;
            case PortDirection.North: return 90f;
            case PortDirection.West: return 180f;
            default: return 270f; // South
        }
    }

    // The existing prefab material is used as a template, so this works in any render pipeline (URP/Built-in)
    private Material FindTemplateMaterial()
    {
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            if (IsMine(r.transform)) continue;
            if (r.sharedMaterial != null) return r.sharedMaterial;
        }
        return null;
    }

    private Material MakeMaterial(Material template, Color color, float emission, float metallic, float smoothness)
    {
        Material m;
        if (template != null)
        {
            m = new Material(template);
        }
        else
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");
            m = new Material(s);
        }

        SetColor(m, color);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);

        if (emission > 0f && m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * emission);
        }
        else if (m.HasProperty("_EmissionColor"))
        {
            m.SetColor("_EmissionColor", Color.black);
        }
        return m;
    }

    private static void SetColor(Material m, Color c)
    {
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
    }

    // Torus in the XY plane, axis along Z
    private static Mesh CreateTorusMesh(float majorRadius, float minorRadius, int segments, int sides)
    {
        int vertCount = (segments + 1) * (sides + 1);
        Vector3[] verts = new Vector3[vertCount];
        Vector3[] normals = new Vector3[vertCount];
        Vector2[] uvs = new Vector2[vertCount];
        int[] tris = new int[segments * sides * 6];

        for (int i = 0; i <= segments; i++)
        {
            float u = (float)i / segments * Mathf.PI * 2f;
            float cu = Mathf.Cos(u);
            float su = Mathf.Sin(u);

            for (int j = 0; j <= sides; j++)
            {
                float v = (float)j / sides * Mathf.PI * 2f;
                float cv = Mathf.Cos(v);
                float sv = Mathf.Sin(v);

                int idx = i * (sides + 1) + j;
                verts[idx] = new Vector3((majorRadius + minorRadius * cv) * cu, (majorRadius + minorRadius * cv) * su, minorRadius * sv);
                normals[idx] = new Vector3(cv * cu, cv * su, sv);
                uvs[idx] = new Vector2((float)i / segments, (float)j / sides);
            }
        }

        int t = 0;
        for (int i = 0; i < segments; i++)
        {
            for (int j = 0; j < sides; j++)
            {
                int a = i * (sides + 1) + j;
                int b = (i + 1) * (sides + 1) + j;

                tris[t++] = a; tris[t++] = b; tris[t++] = a + 1;
                tris[t++] = b; tris[t++] = b + 1; tris[t++] = a + 1;
            }
        }

        Mesh mesh = new Mesh { name = "RingTorus" };
        mesh.vertices = verts;
        mesh.normals = normals;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateBounds();
        return mesh;
    }
}