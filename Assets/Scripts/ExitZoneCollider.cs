using UnityEngine;

public class ExitZoneTrigger : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        VehicleAI car = other.GetComponentInParent<VehicleAI>();
        if (car == null) return;

        other.enabled = false;

        if (!car.IsCrashed && GameManager.Instance != null)
        {
            int gained = GameManager.Instance.RegisterSafeExit();
            if (gained > 0)
            {
                GameManager.Instance.SpawnFloatingText(
                    car.transform.position,
                    $"+{gained}",
                    GameManager.Instance.scoreGlowColor
                );
            }
        }

        Destroy(car.gameObject);
    }
}