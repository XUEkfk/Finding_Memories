/// <summary>
/// 一般場景物件的共用互動介面。
/// 具體物件自行實作互動行為，玩家只負責呼叫 Interact。
/// </summary>
public interface IInteractable
{
    void Interact();
}
