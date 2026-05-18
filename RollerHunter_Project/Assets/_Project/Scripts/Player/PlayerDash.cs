using System.Collections;
using UnityEngine;

public class PlayerDash : MonoBehaviour
{
    private Rigidbody rb;

    public float boostSpeed = 35f;
    public float boostDuration = 0.3f;
    public float boostCooldown = 1f;

    private bool canBoost = true;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.LeftShift) && canBoost)
        {
            StartCoroutine(Boost());
        }
    }

    public void ApplyDashUpgrade(float speedMultiplier, float cooldownMultiplier, float durationMultiplier)
    {
        if (speedMultiplier > 0f)
        {
            boostSpeed *= speedMultiplier;
        }

        if (cooldownMultiplier > 0f)
        {
            boostCooldown = Mathf.Max(0.05f, boostCooldown * cooldownMultiplier);
        }

        if (durationMultiplier > 0f)
        {
            boostDuration = Mathf.Max(0.05f, boostDuration * durationMultiplier);
        }
    }

    IEnumerator Boost()
    {
        canBoost = false;

        Vector3 direccion = transform.forward;
        direccion.y = 0;
        direccion.Normalize();

        float tiempo = 0f;

        while (tiempo < boostDuration)
        {
            rb.AddForce(direccion * boostSpeed, ForceMode.Acceleration);

            tiempo += Time.deltaTime;

            yield return null;
        }

        yield return new WaitForSeconds(boostCooldown);

        canBoost = true;
    }
}
