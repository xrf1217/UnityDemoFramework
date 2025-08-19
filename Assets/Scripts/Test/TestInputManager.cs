using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TestInputManager : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        _canvasRectTransform = GameObject.Find("Canvas").GetComponent<RectTransform>();
        InputManager.Instance.AddListener(5,OnClick);
        InputManager.Instance.AddListener(InputType.OnMove,OnDrag);
        InputManager.Instance.AddListener(InputType.OnMoveBegin,OnMoveBegin);
    }

    private RectTransform _canvasRectTransform;
    private Vector2 _moveStart;
    private Vector3 _startPostion;
    private void OnMoveBegin(Vector2 obj)
    {
        _moveStart = obj;
        _startPostion = transform.position;
    }


    private void OnDrag(Vector2 obj)
    {
        var offset = obj - _moveStart;
        Debug.Log($"canvasRectTransform:{_canvasRectTransform.rect.width}");
        var precent = offset.x/_canvasRectTransform.rect.width;
        Debug.Log($"precent:{precent}");
        var position=  _startPostion + new Vector3(precent * moveSpeed,0, 0);
        MoveFish(position);
    }

    private float moveSpeed = 1.75f;

    private void MoveFish(Vector3 positon)
    {
        if (positon.x > 1.75f)
        {
            positon.x = 1.75f;
        }
        if (positon.x <- 1.75f)
        {
            positon.x = -1.75f;
        }

        transform.position = positon;
    }
    private void OnClick(Vector2 obj)
    {
        Debug.Log(obj);
    }
   


    // Update is called once per frame
    void Update()
    {
        
    }
}
