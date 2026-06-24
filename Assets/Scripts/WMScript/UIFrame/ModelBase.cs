using UnityEngine.Events;

/* 
 * 描述：MVC框架模型基类
 * 作者：sine5RAD
 */
public class ModelBase<T> where T : ModelBase<T>
{
    private event UnityAction<T> OnUpdate;

    protected void Update()
    {
        OnUpdate?.Invoke(this as T);
    }

    public void AddListener(UnityAction<T> call)
    {
        OnUpdate += call;
    }
    public void RemoveListener(UnityAction<T> call)
    {
        OnUpdate -= call;
    }
}
