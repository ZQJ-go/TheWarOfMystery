using System.Collections;
using System.Collections.Generic;
using BalanceSystem;
using PropertySystem;
using UnityEngine;

/* 
 * 描述：
 * 作者：sine5RAD
 */
public class ShopModel : ModelBase<ShopModel>
{
    private static readonly int _maxGoodsNum = 16; // 商店中最大道具数量
    private static readonly int _minGoodsNum = 2; // 商店中最少道具数量
    public List<KeyValuePair<PropertyType, bool>> propertyBases = new(); // 商店中可购买的道具列表, bool表示是否被锁定

    /// <summary>
    /// 随机生成商店中的道具列表（保留锁定道具），并按关卡阶段做权重抽取。
    /// </summary>
    /// <param name="num">道具数量</param>
    public void RandomlizedGoodList(int num)
    {
        num = Mathf.Clamp(num, _minGoodsNum, _maxGoodsNum);
        int stage = MapGenerator.Instance != null ? MapGenerator.Instance.lv : 1;

        int cnt = 0;
        for (cnt = 0; cnt < propertyBases.Count && cnt < num; cnt++)
        {
            if (propertyBases[cnt].Value) // 已锁定的道具保持不变
            {
                continue;
            }

            propertyBases[cnt] = new KeyValuePair<PropertyType, bool>(GetWeightedRandomProperty(stage), false);
        }

        for (; cnt < num; cnt++)
        {
            propertyBases.Add(new KeyValuePair<PropertyType, bool>(GetWeightedRandomProperty(stage), false));
        }

        // 超出目标数量时，仅移除未锁定道具。
        int index = num;
        while (index < propertyBases.Count)
        {
            if (propertyBases[index].Value)
            {
                index++;
                continue;
            }

            propertyBases.RemoveAt(index);
        }

        Update();
    }

    public void Lock(int index, bool islocked)
    {
        if (index >= 0 && index < propertyBases.Count)
        {
            propertyBases[index] = new KeyValuePair<PropertyType, bool>(propertyBases[index].Key, islocked);
            Update();
        }
    }

    public void Purchase(int index)
    {
        if (index >= 0 && index < propertyBases.Count)
        {
            propertyBases.RemoveAt(index);
            Update();
        }
        else
        {
            Debug.LogError($"购买失败：索引 {index} 超出范围");
        }
    }

    /// <summary>
    /// 按配表权重抽取一个商店道具。
    /// </summary>
    private static PropertyType GetWeightedRandomProperty(int stage)
    {
        PropertyType[] allTypes = (PropertyType[])System.Enum.GetValues(typeof(PropertyType));
        int totalWeight = 0;
        for (int i = 0; i < allTypes.Length; i++)
        {
            totalWeight += BalanceTables.GetShopWeight(allTypes[i], stage);
        }

        if (totalWeight <= 0)
        {
            return allTypes[Random.Range(0, allTypes.Length)];
        }

        int roll = Random.Range(0, totalWeight);
        int accumulated = 0;
        for (int i = 0; i < allTypes.Length; i++)
        {
            accumulated += BalanceTables.GetShopWeight(allTypes[i], stage);
            if (roll < accumulated)
            {
                return allTypes[i];
            }
        }

        return allTypes[allTypes.Length - 1];
    }
}
