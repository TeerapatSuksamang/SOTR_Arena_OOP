namespace SOTR
{
    public interface IInteractable
    {
        bool CanInteract(TributeCharacter tribute);
        void Interact(TributeCharacter tribute);
    }
}
