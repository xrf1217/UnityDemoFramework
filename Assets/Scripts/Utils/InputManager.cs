using System;
using System.Collections.Generic;
using UnityEngine;

public class InputManager
{
    const float DefaultMoveTolerace = 10;
    private static InputManager instance;
    public static InputManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = new InputManager();
            }
            return instance;
        }
    }

    private event Action<Vector2> m_onTouchBegin;
    private event Action<Vector2> m_onTouchEnd;
    private event Action<Vector2> m_onClick;
    private event Action<Vector2> m_onMoveBegin;
    private event Action<Vector2> m_onMove;
    private event Action<Vector2> m_onMoveEnd;
    private event Action<Vector2> m_onScale;
    private event Action<Vector2> m_onEndLongPress;
    private event Action<Vector2> m_onLongPress;
    private event Action<Vector2> m_onDoubleClick;
    //private event Action<Vector2> m_onContinuousClick;

    private Dictionary<int, List<Action<int>>> m_onKeyPressed;
    private List<int> keys;

    private float m_tolerace = DefaultMoveTolerace;
    private float m_longPressTime = 0.5f;

    private bool m_active;

    private static bool m_isTouchOnUI;
    private static GameObject m_touchObject;
    private bool m_isTouch;
    private bool m_isMove;
    private bool m_isScale;
    private bool m_hasSendLongPress;
    private float m_timer;
    private float m_dis;

    private bool m_isClicked;
    private float m_clickTimer;

    private Touch m_touch;
    private Touch m_touchScale;
    private Vector2 m_pointPos;
    private Vector2 m_realPos;
    private Vector2 m_scaleDelta;

    public bool Active { get { return m_active; } set { SetActive(value); }}
    public static bool IsTouchOnUI
    {
        get
        {
            return m_isTouchOnUI;
        }
    }

    public float MoveTolerace
    {
        get
        {
            return m_tolerace;
        }

        set
        {
            m_tolerace = value;
        }
    }

    public void ResetMoveTolerace()
    {
        m_tolerace = DefaultMoveTolerace;
    }

    public static GameObject TouchObject
    {
        get
        {
            return m_touchObject;
        }
    }

    private static Camera m_uiCamara;
    public static Camera uiCamera
    {
        get
        {
            if (m_uiCamara == null)
                m_uiCamara = GameObject.Find("Canvas/Cameras/UICamera").GetComponent<Camera>();
            return m_uiCamara;
        }
    }

    public Vector2 touchPos
    {
        get { return m_isTouch ? m_pointPos : Vector2.zero; }
    }

    public InputManager()
    {
        keys = new List<int>();
        m_onKeyPressed = new Dictionary<int, List<Action<int>>>();
        m_scaleDelta = Vector2.zero;
        m_active = true;
        //Scheduler.Instance.RepeatCall(0, OnUpdate);
    }

    public void OnUpdate(float dt)
    {
        if (!m_active) return;

        if (!Application.isMobilePlatform)
        {
            #region Mouse Operate

            if (Input.GetMouseButtonDown(0))
            {
                m_isTouch = true;
                m_isMove = false;
                m_hasSendLongPress = false;
                m_pointPos = Input.mousePosition;
                if (Input.touchCount > 0)
                    m_pointPos = Input.GetTouch(0).position;
                m_timer = 0;
                m_isTouchOnUI = UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
                if (m_isTouchOnUI)
                    m_touchObject = UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject;
                else
                    m_touchObject = null;
                if (m_onTouchBegin != null)
                    m_onTouchBegin(m_pointPos);
            }

            if (m_isTouch && Input.GetMouseButton(0))
            {
                m_timer += Time.deltaTime;
                m_realPos = Input.mousePosition;
                if (Input.touchCount > 0)
                    m_realPos = Input.GetTouch(0).position;
                if (!m_isMove)
                {
                    m_dis = Vector2.Distance(m_realPos, m_pointPos);
                    if (m_dis > m_tolerace)
                    {
                        m_isMove = true;
                        if (m_onMoveBegin != null)
                            m_onMoveBegin(m_realPos);
                    }

                    if (!m_isMove && !m_hasSendLongPress && m_timer > m_longPressTime)
                    {
                        if (m_onLongPress != null)
                            m_onLongPress(m_realPos);
                        m_hasSendLongPress = true;
                    }
                }
                else
                {
                    if (m_onMove != null)
                        m_onMove(m_realPos);
                }
            }

            if (m_isTouch && Input.GetMouseButtonUp(0))
            {
                m_realPos = Input.mousePosition;
                if (Input.touchCount > 0)
                    m_realPos = Input.GetTouch(0).position;
                if (m_isMove && m_onMoveEnd != null)
                    m_onMoveEnd(m_realPos);

                if (!m_isMove && m_timer > m_longPressTime) //长按和点击不同不能同时出现
                {
                    if (m_onEndLongPress != null)
                        m_onEndLongPress(m_realPos);
                }
                else if (!m_isMove && m_onClick != null)
                {
                    m_onClick(m_realPos);

                    if (!m_isClicked)
                    {
                        m_isClicked = true;
                        m_clickTimer = 0;
                    }
                    else
                    {
                        m_isClicked = false;
                        m_clickTimer = 0;
                        if (m_onDoubleClick != null)
                        {
                            m_onDoubleClick(m_realPos);
                        }
                    }
                }

                if (m_isMove)
                {
                    m_isClicked = false;
                    m_clickTimer = 0;
                }

                m_isMove = false;
                m_isTouch = false;
                if (m_onTouchEnd != null)
                    m_onTouchEnd(m_realPos);
                m_isTouchOnUI = false;
                m_touchObject = null;
            }

            m_scaleDelta.x = Input.GetAxis("Mouse ScrollWheel");
            if (m_scaleDelta.x != 0 && m_onScale != null)
                m_onScale(m_scaleDelta);

            #endregion
            #region KeyBoard Operate
            // if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            // {
            //     CSharpLuaBridge.InputEnterKey();
            // }
            #endregion
            
        }
        else
        {
            #region Touch Operate
            if (Input.touchCount > 0)
            {
                m_touch = Input.GetTouch(Input.touchCount - 1);

                if (Input.touchCount == 1 && m_touch.phase == TouchPhase.Began)
                {
                    m_isTouch = true;
                    m_isMove = false;
                    m_hasSendLongPress = false;
                    m_pointPos = m_touch.position;
                    m_timer = 0;

                    m_isTouchOnUI = UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject(m_touch.fingerId);
                    if (m_isTouchOnUI)
                        m_touchObject = UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject;
                    else
                        m_touchObject = null;

                    if (m_onTouchBegin != null)
                        m_onTouchBegin(m_pointPos);
                }

                if (m_isTouch && (m_touch.phase == TouchPhase.Stationary || m_touch.phase == TouchPhase.Moved))
                {
                    m_realPos = m_touch.position;
                    m_timer += Time.deltaTime;
                    if (!m_isMove)
                    {
                        m_dis = Vector2.Distance(m_realPos, m_pointPos);
                        if (m_dis > m_tolerace)
                        {
                            m_isMove = true;
                            if (m_onMoveBegin != null)
                                m_onMoveBegin(m_realPos);
                        }

                        if (!m_isMove && !m_hasSendLongPress && m_timer > m_longPressTime)
                        {
                            if (m_onLongPress != null)
                                m_onLongPress(m_realPos);
                            m_hasSendLongPress = true;
                        }
                    }
                    else
                    {
                        if (m_onMove != null)
                            m_onMove(m_realPos);
                    }
                }

                if (m_isTouch && (m_touch.phase == TouchPhase.Ended || m_touch.phase == TouchPhase.Canceled))
                {
                    m_realPos = m_touch.position;
                    if (m_isMove && m_onMoveEnd != null)
                        m_onMoveEnd(m_realPos);

                    if (!m_isMove && m_timer > m_longPressTime) //长按和点击不同不能同时出现
                    {
                        if (m_onEndLongPress != null)
                            m_onEndLongPress(m_realPos);
                    }
                    else if (!m_isMove && m_onClick != null)
                    {
                        m_onClick(m_realPos);
                        if (!m_isClicked)
                        {
                            m_isClicked = true;
                            m_clickTimer = 0;
                        }
                        else
                        {
                            m_isClicked = false;
                            m_clickTimer = 0;
                            if (m_onDoubleClick != null)
                            {
                                m_onDoubleClick(m_realPos);
                            }
                        }
                    }
                    if (m_isMove)
                    {
                        m_isClicked = false;
                        m_clickTimer = 0;
                    }

                    m_isMove = false;
                    m_isTouch = false;
                    if (m_onTouchEnd != null)
                        m_onTouchEnd(m_realPos);
                    m_isTouchOnUI = false;
                    m_touchObject = null;
                }

                if (!m_isTouch && Input.touchCount == 2)
                {
                    m_touchScale = Input.GetTouch(1);
                    if (m_touch.phase == TouchPhase.Began && m_touchScale.phase == TouchPhase.Began)
                    {
                        m_scaleDelta.y = Vector2.Distance(m_touch.position, m_touchScale.position);
                        m_isScale = true;
                    }
                }
                if (m_isScale && (m_touch.phase == TouchPhase.Moved || m_touchScale.phase == TouchPhase.Moved))
                {
                    m_dis = Vector2.Distance(m_touch.position, m_touchScale.position);
                    m_scaleDelta.x = (m_dis/m_scaleDelta.y) - 1;
                    m_scaleDelta.y = m_dis;
                    if (m_onScale != null)
                        m_onScale(m_scaleDelta);
                }

                if (m_isScale && (m_touch.phase == TouchPhase.Ended || m_touchScale.phase == TouchPhase.Ended ||
                                 m_touch.phase == TouchPhase.Canceled || m_touchScale.phase == TouchPhase.Canceled))
                {
                    m_isScale = false;
                }
            }
            #endregion
        }

        if (Input.anyKeyDown)
        {
            for (int i = 0; i < keys.Count; i++)
            {
                if (Input.GetKeyDown((KeyCode) keys[i]))
                {
                    List<Action<int>> handlers;
                    if (m_onKeyPressed.TryGetValue(keys[i], out handlers))
                    {
                        for (int j = 0; j < handlers.Count; j++)
                        {
                            handlers[j](keys[i]);
                        }
                    }
                }
            }
        }
        if (m_isClicked)
        {
            m_clickTimer += Time.deltaTime;
            if (m_clickTimer >= 0.5f)
            {
                m_isClicked = false;
                m_clickTimer = 0;
            }
        }
    }

    public void AddListener(int itype, Action<Vector2> handler)
    {
        AddListener((InputType)itype, handler);
    }

    public void AddListener(InputType itype, Action<Vector2> handler)
    {
        switch (itype)
        {
            case InputType.OnClick:
                m_onClick -= handler;
                m_onClick += handler;
                break;
            case InputType.OnEndLongPress:
                m_onEndLongPress -= handler;
                m_onEndLongPress += handler;
                break;
            case InputType.OnLongPress:
                m_onLongPress -= handler;
                m_onLongPress += handler;
                break;
            case InputType.OnMoveBegin:
                m_onMoveBegin -= handler;
                m_onMoveBegin += handler;
                break;
            case InputType.OnMove:
                m_onMove -= handler;
                m_onMove += handler;
                break;
            case InputType.OnMoveEnd:
                m_onMoveEnd -= handler;
                m_onMoveEnd += handler;
                break;
            case InputType.OnTouchBegin:
                m_onTouchBegin -= handler;
                m_onTouchBegin += handler;
                break;
            case InputType.OnTouchEnd:
                m_onTouchEnd -= handler;
                m_onTouchEnd += handler;
                break;
            case InputType.OnScale:
                m_onScale -= handler;
                m_onScale += handler;
                break;
            case InputType.OnDoubleClick:
                m_onDoubleClick -= handler;
                m_onDoubleClick += handler;
                break;
        }
    }

    public void RemoveListener(int itype, Action<Vector2> handler)
    {
        RemoveListener((InputType)itype, handler);
    }

    public void RemoveListener(InputType itype, Action<Vector2> handler)
    {
        switch (itype)
        {
            case InputType.OnClick:
                m_onClick -= handler;
                break;
            case InputType.OnEndLongPress:
                m_onEndLongPress -= handler;
                break;
            case InputType.OnLongPress:
                m_onLongPress -= handler;
                break;
            case InputType.OnMoveBegin:
                m_onMoveBegin -= handler;
                break;
            case InputType.OnMove:
                m_onMove -= handler;
                break;
            case InputType.OnMoveEnd:
                m_onMoveEnd -= handler;
                break;
            case InputType.OnTouchBegin:
                m_onTouchBegin -= handler;
                break;
            case InputType.OnTouchEnd:
                m_onTouchEnd -= handler;
                break;
            case InputType.OnScale:
                m_onScale -= handler;
                break;
            case InputType.OnDoubleClick:
                m_onDoubleClick -= handler;
                break;
        }
    }

    public void RemoveListeners(int itype)
    {
        RemoveListeners((InputType) itype);
    }

    public void RemoveListeners(InputType itype)
    {
        switch (itype)
        {
            case InputType.OnClick:
                m_onClick = null;
                break;
            case InputType.OnEndLongPress:
                m_onEndLongPress = null;
                break;
            case InputType.OnLongPress:
                m_onLongPress = null;
                break;
            case InputType.OnMoveBegin:
                m_onMoveBegin = null;
                break;
            case InputType.OnMove:
                m_onMove = null;
                break;
            case InputType.OnMoveEnd:
                m_onMoveEnd = null;
                break;
            case InputType.OnTouchBegin:
                m_onTouchBegin = null;
                break;
            case InputType.OnTouchEnd:
                m_onTouchEnd = null;
                break;
            case InputType.OnScale:
                m_onScale = null;
                break;
            case InputType.OnDoubleClick:
                m_onDoubleClick = null;
                break;
        }
    }


    public void AddKeyPressListener(int keyCode, Action<int> handler)
    {
        List<Action<int>> handlers;
        if (!m_onKeyPressed.TryGetValue(keyCode, out handlers))
        {
            handlers = new List<Action<int>>();
            m_onKeyPressed.Add(keyCode, handlers);

            if(!keys.Contains(keyCode))
                keys.Add(keyCode);
        }

        if (!handlers.Contains(handler))
        {
            handlers.Add(handler);
        }
    }

    public void RemoveKeyPressListener(int keyCode, Action<int> handler)
    {
        List<Action<int>> handlers;
        if (m_onKeyPressed.TryGetValue(keyCode, out handlers))
        {
            handlers.Remove(handler);
            if (handlers.Count <= 0)
            {
                m_onKeyPressed.Remove(keyCode);
                keys.Remove(keyCode);
            }
        }
    }

    public void SetActive(bool active)
    {
        if (!active)
        {
            m_isTouchOnUI = false;
            m_isTouch  = false;
            m_isMove = false;
            m_isScale = false;
        }
        m_active = active;
    }
}

public enum InputType
{
    OnTouchBegin = 0,
    OnLongPress = 1,
    OnMoveBegin = 2,
    OnMove = 3,
    OnMoveEnd = 4,
    OnClick = 5,
    OnTouchEnd = 6,
    OnScale = 7,
    OnEndLongPress = 8,
    OnDoubleClick = 9,
}