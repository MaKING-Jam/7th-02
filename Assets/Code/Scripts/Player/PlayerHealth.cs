using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using CurtainCall.Clap;

public class PlayerHealth : MonoBehaviour
{
    public int maxLife = 3;              //최대 라이프
    public float invincibleTime = 1f;    //맞은 뒤 무적 시간(초)
    public Image[] hearts;               //하트 Image 3개
    public GameObject gameOverPrefab;     //게임오버 화면

    private int currentLife;
    public bool IsGameOver => currentLife <= 0;
    public Transform StageCanvas =>                // 하트가 있는 스테이지 Canvas
        hearts.Length > 0 && hearts[0] != null ? hearts[0].canvas.rootCanvas.transform : null;
    private float invincibleTimer;
    private SpriteRenderer sr;

    void Start()
    {
        currentLife = maxLife;
        sr = GetComponentInChildren<SpriteRenderer>();
        UpdateHearts();
    }

    void Update()
    {
        if (invincibleTimer > 0f)
        {
            invincibleTimer -= Time.deltaTime;
            sr.enabled = Mathf.FloorToInt(invincibleTimer * 5f) % 2 == 0;

            if (invincibleTimer <= 0f)
                sr.enabled = true;
        }       
    }

    void OnTriggerEnter2D(Collider2D other) { CheckEnemy(other); }
    void OnTriggerStay2D(Collider2D other) { CheckEnemy(other); }

    void CheckEnemy(Collider2D other)
    {
        if (other.CompareTag("Enemy"))
            TakeDamage();
    }

    void TakeDamage()
    {
        if (currentLife <= 0 || invincibleTimer > 0f) return;   //게임오버거나 무적이면 무시

        currentLife--;
        AudioManager.PlayHurt();
        UpdateHearts();

        if (currentLife <= 0) {

            PlayerMovement movement = GetComponent<PlayerMovement>();
            if (movement != null) 
                movement.enabled = false;

            foreach (KeyboardClapSource keyboard in FindObjectsOfType<KeyboardClapSource>())
                keyboard.enabled = false;
            if (MicClapDetector.Instance != null)
                MicClapDetector.Instance.enabled = false;

            AudioManager.StopChase();
            Instantiate(gameOverPrefab);    //게임오버 화면 띄우기
        }
        else
            invincibleTimer = invincibleTime; //2초 무적 시작
    }

    void UpdateHearts()
    {
        for (int i = 0; i < hearts.Length; i++)
            hearts[i].enabled = i < currentLife;   //남은 생명만큼만 하트 표시
    }
}