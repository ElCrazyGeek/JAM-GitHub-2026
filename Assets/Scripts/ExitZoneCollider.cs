using UnityEngine;

public class ExitZoneTrigger : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        VehicleAI car = other.GetComponentInParent<VehicleAI>();
        if (car == null) return;

        // Desactiva el collider del carro al instante para evitar doble conteo
        other.enabled = false;

        if (!car.IsCrashed && GameManager.Instance != null)
        {
            GameManager.Instance.RegisterSafeExit();
        }

        Destroy(car.gameObject);
    }
}