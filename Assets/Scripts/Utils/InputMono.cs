using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class InputMono : MonoBehaviour
{
    void Update()
    {
        InputManager.Instance.OnUpdate(Time.deltaTime);
    }
}
