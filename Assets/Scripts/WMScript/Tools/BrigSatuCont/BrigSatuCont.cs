using UnityEngine;
 
[ExecuteInEditMode] // 编辑态可以查看脚本运行效果
[RequireComponent(typeof(Camera))] // 需要相机组件
public class BrigSatuCont : MonoBehaviour {
    [Range(0.1f, 3.0f)]
    public float brightness = 1.0f; // 亮度
    [Range(0.1f, 3.0f)]
    public float saturation = 1.0f; // 饱和度
    [Range(0.1f, 3.0f)]
    public float contrast = 1.0f; // 对比度
    private Material material; // 材质
 
    private void Start() {
        material = new Material(Shader.Find("MyShader/BrightnessSaturationContrast"));
        material.hideFlags = HideFlags.DontSave;
    }
 
    //[ImageEffectOpaque] // 在不透明的Pass执行完毕后立即调用OnRenderImage方法
    void OnRenderImage(RenderTexture src, RenderTexture dest) {
        if (material != null) {
            material.SetFloat("_Brightness", brightness); // 设置亮度
            material.SetFloat("_Saturation", saturation); // 设置饱和度
            material.SetFloat("_Contrast", contrast); // 设置对比度
            Graphics.Blit(src, dest, material);
        } else {
            Graphics.Blit(src, dest);
        }
    }
}