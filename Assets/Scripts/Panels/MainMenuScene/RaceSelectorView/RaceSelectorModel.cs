using System.Collections.Generic;
using CampSystem;
using UnityEngine;

[System.Serializable]
public class RaceInfo
{
    public CampType raceType;
    public string description;
    public string effect;
}

public class RaceSelectorModel: ModelBase<RaceSelectorModel>
{
    private static readonly Dictionary<CampType, RaceInfo> _raceInfoDict = new Dictionary<CampType, RaceInfo>();
    private static bool _raceInfoLoaded;

    public GameInitData initData;

    public static void LoadRaceInfoFromCsv()
    {
        if (_raceInfoLoaded)
        {
            return;
        }

        _raceInfoLoaded = true;
        _raceInfoDict.Clear();

        var csvAsset = Resources.Load<TextAsset>("Data/Race/RaceInfo");
        if (csvAsset == null)
        {
            Debug.LogWarning("未找到种族配置文件：Resources/Data/Race/RaceInfo.csv");
            return;
        }

        var lines = csvAsset.text.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith("#"))
            {
                continue;
            }

            var columns = line.Split(new[] { ',' }, 3);
            if (columns.Length < 3)
            {
                Debug.LogWarning($"种族配置行格式错误：{line}");
                continue;
            }

            var raceName = columns[0].Trim();
            if (!System.Enum.TryParse(raceName, out CampType raceType) || raceType == CampType.无)
            {
                Debug.LogWarning($"种族配置行中的种族类型无效：{raceName}");
                continue;
            }

            _raceInfoDict[raceType] = new RaceInfo
            {
                raceType = raceType,
                description = columns[1].Trim(),
                effect = columns[2].Trim()
            };
        }
    }

    public bool TryGetRaceInfo(CampType raceType, out RaceInfo raceInfo)
    {
        LoadRaceInfoFromCsv();
        return _raceInfoDict.TryGetValue(raceType, out raceInfo);
    }

    public void SetRace(CampType race)
    {
        initData.race = race;
        Update();
    }
    public void AddRaceIndex(int index)
    {
        initData.race = (CampType)(((int)initData.race + index + System.Enum.GetValues(typeof(CampType)).Length) % System.Enum.GetValues(typeof(CampType)).Length);
        if (initData.race == CampType.无 && index > 0)
        {
            AddRaceIndex(1);
            return;
        }
        if (initData.race == CampType.无 && index < 0)
        {
            AddRaceIndex(-1);
            return;
        }
        Update();
    }
}