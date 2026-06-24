using System.Collections;
using System.Collections.Generic;
using BuildingSystem;
using UnityEngine;

/* 
 * 描述：
 * 作者：sine5RAD
 */
public class BuildingModel : ModelBase<BuildingModel>
{
    public BuildingType selectedBuildingType;
    public BuildingTotalType selectedBuildingTotalType;
    public BuildingModel()
    {
        selectedBuildingTotalType = BuildingTotalType.城市;
        selectedBuildingType = BuildingType.无;
    }
    public void SelectBuildingType(BuildingType type)
    {
        selectedBuildingType = type;
        Update();
    }
    public void SelectBuildingTotalType(BuildingTotalType totalType)
    {
        selectedBuildingTotalType = totalType;
        selectedBuildingType = BuildingType.无; // 切换总类型时重置具体类型
        Update();
    }

}
