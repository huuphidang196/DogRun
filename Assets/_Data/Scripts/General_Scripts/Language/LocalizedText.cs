using TMPro;
using UnityEngine;

/// <summary>
/// Gắn cạnh TextMeshPro (trong cảnh hoặc trên UI): tự hiện chữ theo Key và tự đổi khi đổi ngôn ngữ.
/// </summary>
public class LocalizedText : StandMonoBehaviour
{
    [SerializeField] private string _Key;
    [SerializeField] private TMP_Text _Text;

    protected override void LoadComponents()
    {
        base.LoadComponents();

        if (this._Text == null)
            this._Text = GetComponent<TMP_Text>();
    }

    protected override void OnEnable()
    {
        base.OnEnable();

        LanguageManager.OnLanguageChanged += this.Refresh;
        this.Refresh();
    }

    protected override void OnDisable()
    {
        base.OnDisable();

        LanguageManager.OnLanguageChanged -= this.Refresh;
    }

    protected virtual void Refresh()
    {
        if (this._Text != null)
            this._Text.text = LanguageManager.Get(this._Key);
    }
}
