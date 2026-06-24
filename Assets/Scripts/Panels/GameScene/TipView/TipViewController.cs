using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/* 
 * 描述：
 * 作者：sine5RAD
 */
public class TipViewController : MonoBehaviour
{
    public Button prev, next;
    public Image tipImage;
    public List<Sprite> tipSprites = new();
    private int currentIndex = 0;
    // Start is called before the first frame update
    void Start()
    {
        prev.onClick.AddListener(() => ShowTip(currentIndex - 1));
        next.onClick.AddListener(() => ShowTip(currentIndex + 1));
        tipImage.sprite = tipSprites[currentIndex];
    }

    private void ShowTip(int index)
    {
        if (index < 0)
        {
            index = tipSprites.Count - 1;
        }
        else if (index >= tipSprites.Count)
        {
            index = 0;
        }
        currentIndex = index;
        tipImage.sprite = tipSprites[currentIndex];
    }
}
