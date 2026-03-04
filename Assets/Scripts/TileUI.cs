using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;


[RequireComponent(typeof(Image))]
public class TileUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler, IPointerUpHandler, IPointerDownHandler
{
    public int row, col;                 // board coordinates (set by GameController)
    public Image background;            

    public TextMeshProUGUI letterText;

    public TextMeshProUGUI orderText;


    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color hoverColor = new Color(0.9f, 0.95f, 1f);
    [SerializeField] private Color selectedColor = new Color(0.4f, 0.7f, 1f);
    [SerializeField] private Color invalidColor = new Color(1f, 0.6f, 0.6f);
    [SerializeField] private Color hintHighlightColor = new Color(1f, 0.9f, 0.4f);
    [SerializeField] private Color validMovesHighlightColor = Color.green;

    private bool isSelected = false;

    private GameUIController controller;

    private void Awake()
    {
        if (background == null) background = GetComponent<Image>();
        if (letterText == null) letterText = GetComponentInChildren<TextMeshProUGUI>();
        if (orderText != null) orderText.text = "";
    }

    /// <summary>
    /// Called by GameController when creating tile. Initializes tile with letter and grid position
    /// </summary>
    /// <param name="owner"></param>
    /// <param name="letter"></param>
    /// <param name="r"></param>
    /// <param name="c"></param>
    public void Initialize(GameUIController owner, char letter, int r, int c)
    {
        controller = owner;
        row = r;
        col = c;

        letterText.text = letter.ToString();
        SetSelected(false);

        SetOrder(0);
    }

    /// <summary>
    /// Visual: show order number (0 = hidden)
    /// </summary>
    /// <param name="order"></param>
    public void SetOrder(int order)
    {
        if (orderText == null) return;
        orderText.text = order > 0 ? order.ToString() : "";
        orderText.gameObject.SetActive(order > 0);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!isSelected) background.color = hoverColor;

        // If dragging 
        if (controller != null && controller.IsPointerDown)
            controller.OnTileHover(this);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!isSelected) background.color = normalColor;

        if (controller != null && controller.IsPointerDown) controller.SelectFirstCellWhileDrag(this);

    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (controller != null) controller.OnTileClicked(this);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        // start drag/selection
        if (controller != null) controller.OnPointerDown(this, eventData);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (controller != null) controller.OnPointerUp(this, eventData);
    }

    public void SetSelected(bool sel)
    {
        isSelected = sel;
        background.color = sel ? selectedColor : normalColor;
        if (!sel) SetOrder(0);
    }

    // Flash invalid selection (red) briefly
    public void FlashInvalid(float duration = 0.25f)
    {
        StopAllCoroutines();
        StartCoroutine(FlashInvalidCoroutine(duration));
    }

    private System.Collections.IEnumerator FlashInvalidCoroutine(float duration)
    {
        Color orig = background.color;
        background.color = invalidColor;
        yield return new WaitForSeconds(duration);
        background.color = isSelected ? selectedColor : normalColor;
    }

    public void HintHighlight()
    {
        background.color = hintHighlightColor;
    }

    public void ValidMovesHighLight()
    {
        // Visual change to indicate valid next move
        background.color = validMovesHighlightColor;
    }

    public void ResetVisual()
    {
        if (isSelected)
            background.color = new Color(0.4f, 0.7f, 1f);
        else
            background.color = Color.white;
    }

}
