using UnityEngine;
using UnityEngine.UI;

/// <summary>Bouton générique qui bascule l'affichage d'un panneau (ouvert/fermé), indépendamment des autres panneaux.</summary>
[RequireComponent(typeof(Button))]
public class PanelToggle : MonoBehaviour
{
    public GameObject panel;

    void Awake() => GetComponent<Button>().onClick.AddListener(Toggle);

    void Toggle()
    {
        if (panel != null) panel.SetActive(!panel.activeSelf);
    }
}
