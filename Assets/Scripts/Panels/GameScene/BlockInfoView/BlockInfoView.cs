using System.Collections;
using System.Collections.Generic;
using MapSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BlockInfoView : MonoBehaviour
{
    public Text blockName, resLv, city, cityLv;
    public Image resImg;

    public void ShowInfo(MapBlock block)
    {
        blockName.text = block.type.ToString();
        resLv.text = block.resourceLevel.ToString();
        switch(block.resource)
        {
            case MapResourcesType.无:
                resImg.gameObject.SetActive(false);
                resLv.text = "无";
                break;
            case MapResourcesType.粮食:
                resImg.gameObject.SetActive(true);
                resImg.sprite = Resources.Load<Sprite>("Art/UI/Corn");
                break;
            case MapResourcesType.森林:
                resImg.gameObject.SetActive(true);
                resImg.sprite = Resources.Load<Sprite>("Art/UI/Wood");
                break;
            case MapResourcesType.矿石:
                resImg.gameObject.SetActive(true);
                resImg.sprite = Resources.Load<Sprite>("Art/UI/Ore");
                break;
        }
        if (block.hasBuilding)
        {
            city.text = $"{block.owner.ToString()} {block.ownerBuilding.type.ToString()}";
            cityLv.text = $"Lv.{block.ownerBuilding.level}";
        }
        else
        {
            city.text = "无";
            cityLv.text = "无";
        }
    }
}
