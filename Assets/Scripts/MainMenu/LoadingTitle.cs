using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using System.Text.RegularExpressions;

public class LoadingTitle : MonoBehaviour
{
    private string int_to_roman(int num)
    {
        string[] m = { "", "M", "MM", "MMM" };
        string[] c = { "", "C", "CC", "CCC", "CD", "D", "DC", "DCC", "DCCC", "CM" };
        string[] x = { "", "X", "XX", "XXX", "XL", "L", "LX", "LXX", "LXXX", "XC" };
        string[] i = { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX" };
        return m[num / 1000] + c[(num % 1000) / 100] + x[(num % 100) / 10] + i[num % 10];
    }


    public void SetTitle(string title = "Loading...")
    {
        TMP_Text textComponent = GetComponent<TMP_Text>();
        if (textComponent != null)
        {
            // If title is "XXX_XXX", remove the underscores and replace numbers with roman numerals
            title = title.Replace("_", " ");
            title = Regex.Replace(title, @"\d+", match => int_to_roman(int.Parse(match.Value)));
            textComponent.text = title;
        }
        else
        {
            Debug.LogError("LoadingTitle: No TextMeshPro component found on this object!");
        }
    }
}
