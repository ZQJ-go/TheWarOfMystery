using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;

/* 
 * 描述：
 * 作者：sine5RAD
 */
public class CameraController : MonoBehaviour
{
    public float 鼠标滚轮步进 = 0.1f;
    public float Y轴最小值 = 0f;
    public float Y轴最大值 = 20f;
    public float 鼠标滚轮平滑时间 = 0.1f;
    public float 键盘移动步进 = 0.1f;

    private float 目标Y值;
    private float 滚轮平滑速度;
    private Camera _camera;
    // Start is called before the first frame update
    void Start()
    {
        _camera = GetComponent<Camera>();
        if (_camera == null)
        {
            _camera = Camera.main;
        }

        目标Y值 = transform.position.y;
    }

    // Update is called once per frame
    void Update()
    {
        float 滚轮输入 = Input.GetAxis("Mouse ScrollWheel");
        if(滚轮输入 != 0)
        {
            float delta = 滚轮输入 * 鼠标滚轮步进;
            目标Y值 = Mathf.Clamp(目标Y值 - delta, Y轴最小值, Y轴最大值);
        }

        Vector3 pos = transform.position;
        pos.y = Mathf.SmoothDamp(pos.y, 目标Y值, ref 滚轮平滑速度, 鼠标滚轮平滑时间);
        transform.position = pos;

        if(Input.GetKey(KeyCode.W))
        {
            transform.position += new Vector3(1, 0, 1).normalized * 键盘移动步进;
        }
        if(Input.GetKey(KeyCode.S))
        {
            transform.position -= new Vector3(1, 0, 1).normalized * 键盘移动步进;
        }
        if(Input.GetKey(KeyCode.A))
        {
            transform.position -= transform.right * 键盘移动步进;
        }
        if(Input.GetKey(KeyCode.D))
        {
            transform.position += transform.right * 键盘移动步进;
        }
    }
}
