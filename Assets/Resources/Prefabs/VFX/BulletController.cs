using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/* 
 * 描述：
 * 作者：sine5RAD
 */
public class BulletController : MonoBehaviour
{
    public float speed = 0.01f; // 子弹速度
    public Vector3 direction; // 子弹移动方向
    public Vector3 targetPosition; // 目标位置
    private Vector3 _startPosition; // 起始位置
    // Start is called before the first frame update
    void Start()
    {
        Debug.Log($"子弹生成，起始位置：{transform.position}，目标位置：{targetPosition}");
        _startPosition = transform.position;
        // 以实际生成位置计算飞行方向，避免外部传入的方向与实例位置不一致。
        direction = targetPosition - transform.position;
        if (direction.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(direction);
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (direction.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(direction);
            transform.position += direction.normalized * speed * Time.deltaTime;
        }
        if(Vector3.Distance(transform.position, _startPosition) > Vector3.Distance(targetPosition, _startPosition))
        {
            Destroy(gameObject);
        }
    }
}
