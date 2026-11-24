using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ContentPurchasingManager : StandMonoBehaviour
{
    [Header("References")]
    [SerializeField] protected ItemExchangeTransaction _ItemExchangeTransaction;
    public ItemExchangeTransaction ItemExchangeTransaction => this._ItemExchangeTransaction;

    [SerializeField] protected ExchangePanelManager _ExchangePanelManager;

    [Header("Selection")]
    [SerializeField] protected ItemButtonExchangeManager _SelectedItemButton;

    [Header("NPC Greeting")]
    [SerializeField] protected GameObject _NPCGreeting;

    [SerializeField] protected float _MinShowTime = 3f;
    [SerializeField] protected float _MaxShowTime = 6f;

    [SerializeField] protected float _MinHideTime = 2f;
    [SerializeField] protected float _MaxHideTime = 5f;

    protected Coroutine _NPCGreetingCoroutine;

    [Header("NPC Greeting Rotation")]
    [SerializeField] protected float _RotationSpeed = 2f;

    protected float _RotationValue;

    protected override void OnEnable()
    {
        base.OnEnable();
        if (this._NPCGreeting == null) return;

        this._NPCGreeting.SetActive(true);

        if (this._NPCGreetingCoroutine != null)
            StopCoroutine(this._NPCGreetingCoroutine);

        this._NPCGreetingCoroutine =
            StartCoroutine(this.NPCGreetingLoop());
    }

    protected override void OnDisable()
    {
        base.OnDisable();

        if (this._NPCGreetingCoroutine == null) return;

        StopCoroutine(this._NPCGreetingCoroutine);
        this._NPCGreetingCoroutine = null;
    }

    protected virtual IEnumerator NPCGreetingLoop()
    {
        while (true)
        {
            // Hiển thị NPC
            this._NPCGreeting.SetActive(true);

            float showTime = UnityEngine.Random.Range(
                this._MinShowTime,
                this._MaxShowTime
            );

            float elapsedTime = 0f;

            while (elapsedTime < showTime)
            {
                this.UpdateNPCRotation();

                elapsedTime += Time.deltaTime;
                yield return null;
            }

            // Ẩn NPC
            this._NPCGreeting.SetActive(false);

            float hideTime = UnityEngine.Random.Range(
                this._MinHideTime,
                this._MaxHideTime
            );

            yield return new WaitForSeconds(hideTime);
        }
    }
    protected virtual void UpdateNPCRotation()
    {
        this._RotationValue = Mathf.PingPong(
            Time.time * this._RotationSpeed,
            2f
        ) - 1f;

        Vector3 rotation = this._NPCGreeting.transform.localEulerAngles;

        rotation.z = this._RotationValue;

        this._NPCGreeting.transform.localEulerAngles = rotation;
    }
    protected override void LoadComponents()
    {
        base.LoadComponents();

        this.LoadItemExchangeTransaction();
        this.LoadExchangePanelManager();
        this.LoadNPCGreeting();
    }
    protected virtual void LoadNPCGreeting()
    {
        if (this._NPCGreeting != null) return;

        Transform npc = transform.Find("NPC_Greeting");

        if (npc == null)
        {
            Debug.LogWarning("Cannot find NPC_Greeting!", this);
            return;
        }

        this._NPCGreeting = npc.gameObject;
    }

    protected virtual void LoadItemExchangeTransaction()
    {
        if (this._ItemExchangeTransaction != null) return;

        this._ItemExchangeTransaction =
            transform.GetComponentInChildren<ItemExchangeTransaction>(true);
    }

    protected virtual void LoadExchangePanelManager()
    {
        if (this._ExchangePanelManager != null) return;

        this._ExchangePanelManager =
            transform.GetComponentInChildren<ExchangePanelManager>(true);

    }

    public virtual void SelectItem(
     ItemButtonExchangeManager itemButton,
     ItemExchangeDataSO itemData,
     ExchangeMode mode)
    {
        if (itemButton == null || itemData == null) return;
        if (this._ExchangePanelManager == null) return;

        if (this._SelectedItemButton != itemButton)
        {
            if (this._SelectedItemButton != null)
                this._SelectedItemButton.SetSelected(false);

            this._SelectedItemButton = itemButton;
            this._SelectedItemButton.SetSelected(true);
        }

        this._ExchangePanelManager.Show(itemData, mode);
    }

    public virtual void ClearSelection()
    {
        if (this._SelectedItemButton != null)
            this._SelectedItemButton.SetSelected(false);

        this._SelectedItemButton = null;
    }

    public virtual void ClearSelection(ItemButtonExchangeManager itemButton)
    {
        if (this._SelectedItemButton != itemButton) return;

        this.ClearSelection();
    }

    public virtual void CloseShop()
    {
        this.ClearSelection();

        if (this._ExchangePanelManager != null)
            this._ExchangePanelManager.ResetPanel();

        gameObject.SetActive(false);
    }
}
