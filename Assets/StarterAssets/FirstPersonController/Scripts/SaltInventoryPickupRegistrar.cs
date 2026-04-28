using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-100)]
public class SaltInventoryPickupRegistrar : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        RegisterSaltPickups();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RegisterSaltPickups();
    }

    private static void RegisterSaltPickups()
    {
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            AddToolAndBlockers(root.transform);

            Transform interactiveRoot = FindInteractiveObjectRoot(root.transform);
            if (interactiveRoot != null)
            {
                AddCollectibles(interactiveRoot);
            }
        }
    }

    private static void AddToolAndBlockers(Transform root)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            ConfigureToolOrBlocker(child);
        }
    }

    private static Transform FindInteractiveObjectRoot(Transform root)
    {
        if (root.name.IndexOf("INTERACTIVE OBJECT", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return root;
        }

        foreach (Transform child in root)
        {
            Transform found = FindInteractiveObjectRoot(child);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }

    private static void AddCollectibles(Transform root)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            string collectibleName = GetCollectibleItemName(child.name);
            if (collectibleName == null)
            {
                continue;
            }

            if (string.Equals(child.name, "salt", StringComparison.OrdinalIgnoreCase))
            {
                DarkenSaltObject(child.gameObject);
            }

            InventoryPickup pickup = child.gameObject.GetComponent<InventoryPickup>();
            if (pickup == null)
            {
                pickup = child.gameObject.AddComponent<InventoryPickup>();
                pickup.destroyOnPickup = true;
                pickup.interactDistance = 2.5f;
                pickup.holdDuration = 0f;
                pickup.interactKey = Key.E;
                pickup.amount = 1;
                Debug.Log($"Added InventoryPickup to collectible object: {child.gameObject.name}");
            }

            pickup.itemName = collectibleName;
            pickup.amount = 1;
            pickup.requireRitualActive = true;
            pickup.lockedPromptMessage = "Light all 3 candles to reveal the ritual objectives";
        }
    }

    private static void ConfigureToolOrBlocker(Transform child)
    {
        if (child == null)
        {
            return;
        }

        if (IsSickleObject(child.name))
        {
            InventoryPickup pickup = child.gameObject.GetComponent<InventoryPickup>();
            if (pickup == null)
            {
                pickup = child.gameObject.AddComponent<InventoryPickup>();
            }

            pickup.itemName = "Sickle";
            pickup.amount = 1;
            pickup.destroyOnPickup = true;
            pickup.interactDistance = 3.5f;
            pickup.holdDuration = 0f;
            pickup.interactKey = Key.E;
            pickup.requireLookAtTarget = true;
            pickup.interactLookAngle = 24f;
            pickup.interactHeightOffset = 0.15f;
            pickup.requireRitualActive = false;
            pickup.lockedPromptMessage = string.Empty;
            return;
        }

        if (IsNatureShieldObject(child.name))
        {
            NatureShieldInteraction shieldInteraction = child.gameObject.GetComponent<NatureShieldInteraction>();
            if (shieldInteraction == null)
            {
                shieldInteraction = child.gameObject.AddComponent<NatureShieldInteraction>();
            }

            shieldInteraction.requiredItemName = "Sickle";
            shieldInteraction.requireRitualActive = false;
        }
    }

    private static bool IsSickleObject(string objectName)
    {
        if (string.IsNullOrWhiteSpace(objectName))
        {
            return false;
        }

        return string.Equals(objectName, "Sickle", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(objectName, "Sickle_001", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsNatureShieldObject(string objectName)
    {
        if (string.IsNullOrWhiteSpace(objectName))
        {
            return false;
        }

        return string.Equals(objectName, "Nature_Shield", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(objectName, "Nature Shield", StringComparison.OrdinalIgnoreCase);
    }

    private static string GetCollectibleItemName(string objectName)
    {
        if (string.Equals(objectName, "salt", StringComparison.OrdinalIgnoreCase))
        {
            return "Salt";
        }

        if (string.Equals(objectName, "Herb_1", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(objectName, "Herb_2", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(objectName, "Herb_3", StringComparison.OrdinalIgnoreCase))
        {
            return "Herb";
        }

        if (string.Equals(objectName, "Totem", StringComparison.OrdinalIgnoreCase))
        {
            return "Blood Moon Totem";
        }

        if (string.Equals(objectName, "Blood_Vase", StringComparison.OrdinalIgnoreCase))
        {
            return "Blood Chalice";
        }

        return null;
    }

    private static void DarkenSaltObject(GameObject saltObject)
    {
        foreach (Renderer renderer in saltObject.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = renderer.materials;
            bool updated = false;

            for (int i = 0; i < materials.Length; i++)
            {
                Material material = materials[i];
                if (material == null)
                {
                    continue;
                }

                Color currentColor = Color.white;
                if (material.HasProperty("_BaseColor"))
                {
                    currentColor = material.GetColor("_BaseColor");
                }
                else if (material.HasProperty("_Color"))
                {
                    currentColor = material.color;
                }

                Color darkerColor = Color.Lerp(currentColor, new Color(0.12f, 0.12f, 0.12f, currentColor.a), 0.65f);

                if (material.HasProperty("_BaseColor"))
                {
                    material.SetColor("_BaseColor", darkerColor);
                }
                else if (material.HasProperty("_Color"))
                {
                    material.color = darkerColor;
                }

                materials[i] = material;
                updated = true;
            }

            if (updated)
            {
                renderer.materials = materials;
            }
        }
    }
}
