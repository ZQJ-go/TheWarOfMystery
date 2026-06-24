using System.Linq;
using CampSystem;
using TMPro;
using TurnSystem;
using UnityEngine;
using UnityEngine.UI;
using WMGame.WMScript.UIFrame;

/* 
 * 描述：
 * 作者：sine5RAD
 */
public class ShopController : MonoBehaviour
{
    private ShopView _view;
    private ShopModel _model;
    private bool _isTurnEndSubscribed;
    public Button quit, refresh;
    public GameObject resourceView;
    public GameObject ItemPrefab, tip;

    private void Start()
    {
        if (UIManager.Instance.CurrentPanel is ShopView shopView)
        {
            _view = shopView;
            _model = new ShopModel();
            quit.onClick.AddListener(() =>
            {
                UIManager.Instance.Pop();
            });

            _model.AddListener(_view.UpdateView);
            refresh.onClick.AddListener(() =>
            {
                RandomlizeGoods();
            });

            int price = 100, resDelta = 10;
            GameObject corn = Instantiate(ItemPrefab, resourceView.transform);
            corn.transform.Find("ItemView/Img").GetComponent<Image>().sprite = Resources.Load<Sprite>("Art/UI/Corn");
            corn.transform.Find("Lock").gameObject.SetActive(false);
            corn.transform.Find("Purchase/Price").GetComponent<TextMeshProUGUI>().text = price.ToString();
            corn.GetComponentsInChildren<Button>().ToList<Button>().ForEach(btn =>
            {
                btn.onClick.AddListener(() =>
                {
                    if(CampDb.Instance.playerCamp.currency >= price)
                    {
                        CampDb.Instance.playerCamp.AddCurrency(-price);
                        CampDb.Instance.playerCamp.resources.food += resDelta;
                        Debug.Log("购买成功");
                    }
                    else
                    {
                        Debug.Log("货币不足");
                    }
                });
            });
            GameObject wood = Instantiate(ItemPrefab, resourceView.transform);
            wood.transform.Find("ItemView/Img").GetComponent<Image>().sprite = Resources.Load<Sprite>("Art/UI/Wood");
            wood.transform.Find("Lock").gameObject.SetActive(false);
            wood.transform.Find("Purchase/Price").GetComponent<TextMeshProUGUI>().text = price.ToString();
            wood.GetComponentsInChildren<Button>().ToList<Button>().ForEach(btn =>
            {
                btn.onClick.AddListener(() =>
                {
                    if(CampDb.Instance.playerCamp.currency >= price)
                    {
                        CampDb.Instance.playerCamp.AddCurrency(-price);
                        CampDb.Instance.playerCamp.resources.wood += resDelta;
                        Debug.Log("购买成功");
                    }
                    else
                    {
                        Debug.Log("货币不足");
                    }
                });
            });
            GameObject ore = Instantiate(ItemPrefab, resourceView.transform);
            ore.transform.Find("ItemView/Img").GetComponent<Image>().sprite = Resources.Load<Sprite>("Art/UI/Ore");
            ore.transform.Find("Lock").gameObject.SetActive(false);
            ore.transform.Find("Purchase/Price").GetComponent<TextMeshProUGUI>().text = price.ToString();
            ore.GetComponentsInChildren<Button>().ToList<Button>().ForEach(btn =>
            {
                btn.onClick.AddListener(() =>
                {
                    if(CampDb.Instance.playerCamp.currency >= price)
                    {
                        CampDb.Instance.playerCamp.AddCurrency(-price);
                        CampDb.Instance.playerCamp.resources.ore += resDelta;
                        Debug.Log("购买成功");
                    }
                    else
                    {
                        Debug.Log("货币不足");
                    }
                });
            });
            RandomlizeGoods();

            // 关键步骤：订阅前先移除一次，避免重复订阅导致同一回合刷新多次。
            TurnController.Instance.onTurnEnd -= RandomlizeGoods;
            TurnController.Instance.onTurnEnd += RandomlizeGoods;
            _isTurnEndSubscribed = true;
        }
        else
        {
            Debug.LogError("当前面板不是 ShopView");
        }
    }

    private void RandomlizeGoods()
    {
        // 关键保护：商店已关闭/销毁时不再刷新，避免访问已销毁对象。
        if (_model == null || _view == null || _view.activeObj == null)
        {
            return;
        }

        int num = Random.Range(3, 3);
        _model.RandomlizedGoodList(num);
    }
    public void SetLock(int index, bool isLocked)
    {
        _model.Lock(index, isLocked);
    }
    public void Purchase(int index)
    {
        _model.Purchase(index);
    }

    private void OnDisable()
    {
        UnbindEvents();
    }

    private void OnDestroy()
    {
        UnbindEvents();
    }

    private void UnbindEvents()
    {
        if (_isTurnEndSubscribed && TurnController.Instance != null)
        {
            TurnController.Instance.onTurnEnd -= RandomlizeGoods;
            _isTurnEndSubscribed = false;
        }

        if (_model != null && _view != null)
        {
            _model.RemoveListener(_view.UpdateView);
        }
    }
}
