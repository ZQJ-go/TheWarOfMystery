using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/* 
 * 描述：海洋动画控制器
 * 作者：sine5RAD
 */
public class OceanContoller : MonoBehaviour
{
    public float maxScrollSpeed = 0.05f; // 海洋纹理滚动速度
    public Vector2 direction = Vector2.right; // 海洋纹理滚动方向
    public Material oceanMaterial; // 海洋材质
    public float acceleration = 0.01f; // 加速度
    private float scrollSpeed = 0f; // 当前滚动速度
    private float accelerationScale = 1;
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        // 逐渐增加滚动速度，直到达到最大值
        if (scrollSpeed < maxScrollSpeed)
        {
            scrollSpeed += acceleration * Time.deltaTime * accelerationScale;
            if (scrollSpeed > maxScrollSpeed)
            {
                scrollSpeed = maxScrollSpeed;
                accelerationScale = -1;
            }
            if(scrollSpeed < 0)
            {
                scrollSpeed = 0;
                accelerationScale = 1;
            }
        }

        // 计算新的纹理偏移
        Vector2 offset = direction.normalized * scrollSpeed * Time.time;

        // 应用新的纹理偏移到海洋材质
        if (oceanMaterial != null)
        {
            oceanMaterial.SetTextureOffset("_MainTex", offset);
        }
    }
}
