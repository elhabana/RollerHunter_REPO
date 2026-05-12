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
