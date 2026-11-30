using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class NochedeLuz : MonoBehaviour
{
    public Light light;
    public float rotationSpeed;
    private void Update()
    {
        light.transform.Rotate(Vector3.up, 20f * Time.deltaTime);
    }
}
