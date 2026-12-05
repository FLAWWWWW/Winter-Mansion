using UnityEngine;

/// <summary>
/// Книга на сцене. Подсветка при приближении работает так же,
/// как у часов: через Interactor + HoverController
/// (объект должен быть на слое Interactable и иметь Collider).
/// По нажатию E открывает BookReader с содержимым этой книги.
/// </summary>
public class BookInteractable : MonoBehaviour, IInteractable
{
    [Header("Interaction")]
    [SerializeField] private string prompt = "Read book";

    [SerializeField] private BookReader bookReader;


    [Header("Book Content")]
    [SerializeField] private string title = "Дневник";

    [Tooltip("Каждый элемент — отдельная страница. Поддерживаются теги TextMeshPro (<b>, <i>, <color>...).")]
    [SerializeField, TextArea(6, 20)]
    private string[] pages =
    {
        "Зима пришла в поместье раньше обычного.\n\n" +
        "Слуги шепчутся, что по ночам в восточном крыле " +
        "слышны шаги, хотя двери там заперты уже много лет.",

        "Часы в холле снова остановились.\n\n" +
        "Отец говорил, что их нельзя трогать, " +
        "пока стрелки не укажут нужное время..."
    };


    [Header("Visual Swap (optional)")]
    [Tooltip("Объект закрытой записки/книги на сцене.")]
    [SerializeField] private GameObject closedModel;
    [Tooltip("Объект открытой записки/книги на сцене.")]
    [SerializeField] private GameObject openedModel;

    private bool _hasBeenOpened;

    public string InteractionPrompt => prompt;


    private void Awake()
    {
        if (closedModel != null)
            closedModel.SetActive(true);

        if (openedModel != null)
            openedModel.SetActive(false);
    }


    public bool Interact(Interactor interactor)
    {
        if (bookReader == null)
        {
            Debug.LogError(
                "BookReader is not assigned!",
                gameObject
            );

            return false;
        }


        // Не открываем книгу повторно,
        // пока окно открыто или идёт анимация.

        if (bookReader.IsBusy)
            return false;


        bool opened = bookReader.Open(title, pages);
        if (opened)
            ShowOpenedModel();

        return opened;
    }


    private void ShowOpenedModel()
    {
        if (_hasBeenOpened)
            return;

        _hasBeenOpened = true;

        if (closedModel != null)
            closedModel.SetActive(false);

        if (openedModel != null)
            openedModel.SetActive(true);
    }


    public void DisableInteraction()
    {
        gameObject.layer = 0;
    }
}
