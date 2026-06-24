using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/* 
 * 描述：
 * 作者：sine5RAD
 */
public class FogScroller : MonoBehaviour
{
    public float scrollSpeed = 0.2f; // 雾纹理滚动速度
    public Vector2 direction = Vector2.right; // 雾纹理滚动方向
    public SpriteRenderer fogImage; // 雾图片组件
    private MaterialPropertyBlock _propertyBlock;
    private Material _runtimeMaterial;
    // Start is called before the first frame update
    void Start()
    {
        if (fogImage == null)
        {
            fogImage = GetComponent<SpriteRenderer>();
        }

        if (fogImage == null || fogImage.sprite == null)
        {
            return;
        }

        _propertyBlock = new MaterialPropertyBlock();

        Shader shader = Shader.Find("Custom/FogScrollerSprite");
        if (shader != null)
        {
            _runtimeMaterial = new Material(shader);
            _runtimeMaterial.mainTexture = fogImage.sprite.texture;
            fogImage.material = _runtimeMaterial;
        }

        Texture texture = fogImage.sprite.texture;
        if (texture != null)
        {
            texture.wrapMode = TextureWrapMode.Repeat;
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (fogImage == null)
        {
            return;
        }

        // 计算新的纹理偏移
        Vector2 offset = direction.normalized * scrollSpeed * Time.time;

        // 应用新的纹理偏移到 SpriteRenderer，不修改共享材质
        if (_propertyBlock != null)
        {
            fogImage.GetPropertyBlock(_propertyBlock);
            _propertyBlock.SetVector("_MainTex_ST", new Vector4(1f, 1f, offset.x, offset.y));
            fogImage.SetPropertyBlock(_propertyBlock);
        }
    }
}
