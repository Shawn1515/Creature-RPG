using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

public class MoneyManager : MonoBehaviour
{
    public static MoneyManager Instance;
    public TextMeshProUGUI moneyText;
    public string moneyTextObjectName = "MoneyAmountText";

    public int money = 0;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        BindMoneyText(SceneManager.GetActiveScene());
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        BindMoneyText(scene);
    }

    private void BindMoneyText(Scene scene)
    {
        moneyText = null;

        foreach (TextMeshProUGUI text in
                 FindObjectsByType<TextMeshProUGUI>(
                     FindObjectsInactive.Include
                 ))
        {
            if (text.gameObject.scene == scene &&
                text.gameObject.name == moneyTextObjectName)
            {
                moneyText = text;
                RefreshMoneyText();
                return;
            }
        }

        if (scene.name == "World")
        {
            Debug.LogWarning(
                "MoneyManager: Could not find a TextMeshProUGUI named '" +
                moneyTextObjectName + "' in the World scene."
            );
        }
    }

    public bool CanAfford(int amount)
    {
        return money >= amount;
    }

    public bool SpendMoney(int amount)
    {
        if (money < amount)
            return false;

        money -= amount;
        RefreshMoneyText();
        return true;
    }

    public void AddMoney(int amount)
    {
        money += amount;
        RefreshMoneyText();
    }

    public void RefreshMoneyText()
    {
        if (moneyText != null)
            moneyText.text = money.ToString();
    }
}