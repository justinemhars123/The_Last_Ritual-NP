using UnityEngine;

public class MonsterEyeGlow : MonoBehaviour
{
    [Header("Eye Glow Settings")]
    public Material eyeMaterial;
    public Color normalEyeColor = Color.black;
    public Color glowingEyeColor = Color.red;
    public float glowIntensity = 2.0f;
    public float glowFadeSpeed = 3f;
    public string eyeMaterialName = "eye"; // Name to search for in material names

    private Color currentEyeColor;
    private bool isGlowing = false;
    private Material originalMaterial;
    private Material glowingMaterial;

    void Start()
    {
        if (eyeMaterial == null)
        {
            // Try to find eye material on this object or children
            Renderer[] renderers = GetComponentsInChildren<Renderer>();
            foreach (Renderer renderer in renderers)
            {
                foreach (Material mat in renderer.materials)
                {
                    if (mat.name.ToLower().Contains(eyeMaterialName.ToLower()))
                    {
                        eyeMaterial = mat;
                        Debug.Log($"MonsterEyeGlow: Found eye material '{mat.name}' on {renderer.gameObject.name}");
                        break;
                    }
                }
                if (eyeMaterial != null) break;
            }

            if (eyeMaterial == null)
            {
                Debug.LogWarning($"MonsterEyeGlow: No eye material found with name containing '{eyeMaterialName}'! Please assign eyeMaterial manually or check eyeMaterialName.");
                enabled = false;
                return;
            }
        }

        // Create a copy of the material for glowing effect
        originalMaterial = eyeMaterial;
        glowingMaterial = new Material(originalMaterial);
        glowingMaterial.name = originalMaterial.name + "_Glowing";

        // Set initial eye color
        currentEyeColor = normalEyeColor;
        UpdateEyeMaterial();
    }

    void Update()
    {
        // Check if monster is in staring state
        RandomRoam monsterScript = GetComponent<RandomRoam>();
        if (monsterScript != null)
        {
            bool shouldGlow = IsMonsterStaring(monsterScript);
            SetGlowing(shouldGlow);
        }

        // Smooth color transition
        Color targetColor = isGlowing ? glowingEyeColor : normalEyeColor;
        currentEyeColor = Color.Lerp(currentEyeColor, targetColor, Time.deltaTime * glowFadeSpeed);

        UpdateEyeMaterial();
    }

    private bool IsMonsterStaring(RandomRoam monster)
    {
        // Access the private currentState field using reflection
        System.Reflection.FieldInfo stateField = typeof(RandomRoam).GetField("currentState", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (stateField != null)
        {
            object stateValue = stateField.GetValue(monster);
            // Assuming MonsterState.Staring is the staring state
            return stateValue.ToString() == "Staring";
        }
        return false;
    }

    public void SetGlowing(bool glowing)
    {
        isGlowing = glowing;
    }

    private void UpdateEyeMaterial()
    {
        if (glowingMaterial != null)
        {
            glowingMaterial.SetColor("_EmissionColor", currentEyeColor * glowIntensity);
            glowingMaterial.EnableKeyword("_EMISSION");

            // Replace the material on all renderers that use the original material
            Renderer[] renderers = GetComponentsInChildren<Renderer>();
            foreach (Renderer renderer in renderers)
            {
                Material[] materials = renderer.materials;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] == originalMaterial)
                    {
                        materials[i] = glowingMaterial;
                        renderer.materials = materials;
                        break;
                    }
                }
            }
        }
    }

    void OnDestroy()
    {
        // Clean up created material
        if (glowingMaterial != null)
        {
            Destroy(glowingMaterial);
        }

        // Reset to original material
        if (originalMaterial != null)
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>();
            foreach (Renderer renderer in renderers)
            {
                Material[] materials = renderer.materials;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] == glowingMaterial)
                    {
                        materials[i] = originalMaterial;
                        renderer.materials = materials;
                        break;
                    }
                }
            }
        }
    }
}