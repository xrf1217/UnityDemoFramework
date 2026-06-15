using UnityEngine;

public class cubeMove : MonoBehaviour
{
    [SerializeField] private Transform centerObject;
    [SerializeField] private float rotateSpeed = 20f;

    private void Update()
    {
        if (centerObject == null)
            return;

        transform.RotateAround(centerObject.position, Vector3.up, rotateSpeed * Time.deltaTime);
    }
}