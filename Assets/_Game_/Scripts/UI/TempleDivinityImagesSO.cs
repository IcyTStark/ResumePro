using Nukebox.Games.GameSaveSystem.Data;
using UnityEngine;

using UnityEngine.UI;

[CreateAssetMenu(fileName = "TempleDivinityImagesSO", menuName = "ScriptableObjects/Parameters/TempleDivinityImagesSO")]
public class TempleDivinityImagesSO : ScriptableObject
{
    [SerializeField] private Sprite[] images;
    [SerializeField] private Sprite[] icons;
        
    public Sprite GetCurrentDivinityTempleImage(bool showCurrentDivinity = false)
    {
        var divinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;

        divinityLevel = showCurrentDivinity ? divinityLevel : divinityLevel + 1;

        divinityLevel = Mathf.Clamp(divinityLevel, 0, icons.Length - 1);
        return images[divinityLevel];
    }

    public Sprite GetCurrentDivinityTempleIcon(bool showCurrentDivinity = false)
    {
        var divinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;

        divinityLevel = showCurrentDivinity ? divinityLevel : divinityLevel + 1;

        divinityLevel = Mathf.Clamp(divinityLevel, 0, icons.Length - 1);
        return icons[divinityLevel];
    }
}