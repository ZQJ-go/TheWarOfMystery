using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class GOAnimeController : MonoBehaviour
{
    public GameObject animeSlot; // 关联的GameObject插槽
    public Dictionary<string, GameObject> animations;
    [ContextMenu("测试播放受击动画")]
    public void 播放受击动画()
    {
        PlayAnimation("受击", 100f);
    }
    [ContextMenu("测试播放子弹动画")]
    public void 播放子弹动画()
    {
        PlayBulletAnimation("子弹", new Vector3(10, 0, 10));
    }
    [ContextMenu("测试播放魔法弹动画")]
    public void 播放魔法弹动画()
    {
        PlayBulletAnimation("魔法弹", new Vector3(10, 0, 10));
    }

    private void Start()
    {
        if (animeSlot == null)
        {
            Debug.LogError("Anime Slot is not assigned!");
        }
        Init();
    }

    private void Init()
    {
        if(animations == null)
        {
            animations = new();
            animations.Add("受击", Resources.Load<GameObject>("Prefabs/VFX/受击"));
            animations.Add("子弹", Resources.Load<GameObject>("Prefabs/VFX/子弹"));
            animations.Add("魔法弹", Resources.Load<GameObject>("Prefabs/VFX/魔法弹"));
            animations.Add("弓箭", Resources.Load<GameObject>("Prefabs/VFX/弓箭"));
            animations.Add("生成", Resources.Load<GameObject>("Prefabs/VFX/生成"));
        }
    }

    public void PlayAnimation(string animationName, float duration)
    {
        Init();
        if (animations.TryGetValue(animationName, out GameObject animationPrefab))
        {
            GameObject animationInstance = Instantiate(animationPrefab, animeSlot.transform);
            animationInstance.GetComponentsInChildren<ParticleSystem>().ToList<ParticleSystem>().ForEach(ps => ps.Play());
            Destroy(animationInstance, duration);
            Debug.Log("播放动画: " + animationName);
        }
        else
        {
            Debug.LogWarning($"Animation '{animationName}' not found in the dictionary.");
        }
    }
    public void PlayBulletAnimation(string animationName, Vector3 target)
    {
        Init();
        if (animations.TryGetValue(animationName, out GameObject animationPrefab))
        {
            GameObject animationInstance = Instantiate(animationPrefab, animeSlot.transform);
            animationInstance.GetComponentsInChildren<ParticleSystem>().ToList<ParticleSystem>().ForEach(ps => ps.Play());
            if(animationInstance.TryGetComponent<BulletController>(out BulletController bulletController))
            {
                bulletController.targetPosition = target;
            }
            else {
                Debug.LogWarning($"Animation '{animationName}' does not have a BulletController component.");
            }
            Debug.Log("播放子弹动画: " + animationName);
        }
        else
        {
            Debug.LogWarning($"Animation '{animationName}' not found in the dictionary.");
        }
    }
}