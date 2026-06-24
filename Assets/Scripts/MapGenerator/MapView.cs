using System.Collections.Generic;
using CampSystem;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace MapSystem
{
    public class MapView : MonoBehaviour
    {
        public GameObject map;
        public GameObject path;
        public GameObject pathParent;// 用于存放路径实例的父物体，可以在编辑器中指定为一个空物体，方便管理路径实例
        public float pathY = 0.75f;// 路径实例的Y坐标，调整这个值可以让路径显示在地块上方，避免和地块重叠

        private readonly List<GameObject> _pathInstances = new List<GameObject>();

        public void UpdateView(MapModel mapModel)
        {
            ClearPathInstances();
            DrawPath(mapModel.shortestPath);
        }

        private void DrawPath(List<Vector2Int> route)
        {
            if (route == null || route.Count < 2 || path == null)
            {
                //Debug.LogWarning("No valid path to draw.");
                return;
            }

            for (int i = 0; i < route.Count - 1; i++)
            {
                Vector2Int from = route[i];
                Vector2Int to = route[i + 1];

                Vector3 midPoint = new Vector3((from.x + to.x) * 0.5f, pathY, (from.y + to.y) * 0.5f);
                Vector3 direction = new Vector3(to.x - from.x, 0f, to.y - from.y);
                Quaternion rotation;
                if(direction == Vector3.forward)
                {
                    rotation = Quaternion.Euler(90f, 0, 0);
                }
                else if(direction == Vector3.back)
                {
                    rotation = Quaternion.Euler(90f, 0, 180f);
                }
                else if(direction == Vector3.right)
                {
                    rotation = Quaternion.Euler(90f, 180f, 90f);
                }
                else if(direction == Vector3.left)
                {
                    rotation = Quaternion.Euler(90f, 0, 90f);
                }
                else
                {
                    rotation = Quaternion.LookRotation(direction);
                }
                GameObject pathInstance = Instantiate(path, midPoint, rotation, pathParent.transform);
                pathInstance.GetComponentInChildren<TextMeshProUGUI>().text = (i + 1).ToString(); // 显示路径节点的顺序
                _pathInstances.Add(pathInstance);
            }
        }

        private void ClearPathInstances()
        {
            for (int i = 0; i < _pathInstances.Count; i++)
            {
                if (_pathInstances[i] != null)
                {
                    Destroy(_pathInstances[i]);
                }
            }

            _pathInstances.Clear();
        }
    }
}