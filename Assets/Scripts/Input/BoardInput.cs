using UnityEngine;
using System.Collections;

/// <summary>
/// Handles board input: click-to-select (two taps) and drag-to-swap.
/// </summary>
public class BoardInput : MonoBehaviour
{
    [SerializeField, Min(0f)] private float dragThresholdPixels = 18f;

    private BoardController _board;
    private SwapHandler _swapHandler;
    private GameManager _gameManager;

    private (int row, int col)? _selectedCell;
    private readonly PointerGestureState _pointerGesture = new PointerGestureState();
    private (int row, int col)? _pointerDownCell;

    public void Init(BoardController board, SwapHandler swapHandler, GameManager gameManager)
    {
        _board = board;
        _swapHandler = swapHandler;
        _gameManager = gameManager;
    }

    private void Update()
    {
        if (_gameManager == null || _swapHandler == null || _gameManager.Flow == null) return;

        // Input gate: only during Idle/Selecting. Delegated to FlowController
        // so animation states (Swapping/Clearing/Falling/Refilling/GameOver)
        // uniformly reject ordinary input.
        if (!_gameManager.Flow.CanAcceptInput)
        {
            CancelPointer();
            return;
        }

        if (Input.GetMouseButtonDown(0)) BeginPointer();
        if (Input.GetMouseButton(0)) UpdatePointerDrag();
        if (Input.GetMouseButtonUp(0)) EndPointer();
    }

    private void BeginPointer()
    {
        _pointerGesture.Press(Input.mousePosition);
        _pointerDownCell = CellAtScreenPosition(Input.mousePosition);
    }

    private void UpdatePointerDrag()
    {
        if (!_pointerGesture.IsPressed) return;

        _pointerGesture.TryStartDrag(Input.mousePosition, dragThresholdPixels);
        if (!_pointerGesture.IsDragging || !_pointerDownCell.HasValue) return;

        var target = CellAtScreenPosition(Input.mousePosition);
        if (!target.HasValue) return;

        var source = _pointerDownCell.Value;
        if (!IsAdjacent(source.row, source.col, target.Value.row, target.Value.col)) return;

        CellData sourceCell = _board.Cells[source.row, source.col];
        CellData targetCell = _board.Cells[target.Value.row, target.Value.col];
        if (sourceCell.IsEmpty || sourceCell.elementType == ElementType.Suitcase) return;
        if (targetCell.IsEmpty || targetCell.elementType == ElementType.Suitcase) return;

        if (_selectedCell.HasValue)
        {
            HighlightCell(_selectedCell.Value.row, _selectedCell.Value.col, false);
            _selectedCell = null;
        }

        CancelPointer();

        if (_gameManager.comboHandler != null &&
            _gameManager.comboHandler.IsCombo(source.row, source.col, target.Value.row, target.Value.col))
        {
            StartCoroutine(ExecuteCombo(source.row, source.col, target.Value.row, target.Value.col));
        }
        else
        {
            StartCoroutine(ExecuteSwap(source.row, source.col, target.Value.row, target.Value.col));
        }
    }

    private void EndPointer()
    {
        bool wasTap = _pointerGesture.Release();
        var cell = _pointerDownCell;
        _pointerDownCell = null;

        if (!wasTap) return;
        if (cell.HasValue) HandleClick(cell.Value);
        else Deselect();
    }

    private void CancelPointer()
    {
        _pointerGesture.Cancel();
        _pointerDownCell = null;
    }

    private (int row, int col)? CellAtScreenPosition(Vector3 screenPosition)
    {
        Camera camera = Camera.main;
        if (camera == null) return null;

        Vector3 worldPos = camera.ScreenToWorldPoint(screenPosition);
        worldPos.z = 0f;
        var cell = _board.WorldToGrid(worldPos);
        if (!Helper.IsInBounds(cell.row, cell.col, _board.Rows, _board.Cols)) return null;
        return cell;
    }

    private void HandleClick((int row, int col) cell)
    {
        if (_board.Cells[cell.row, cell.col].IsEmpty) return;
        // Suitcases are not player-movable: tapping one just clears any
        // current selection (you can only clear suitcases by matching next
        // to them or hitting them with a special).
        if (_board.Cells[cell.row, cell.col].elementType == ElementType.Suitcase)
        {
            Deselect();
            return;
        }
        if (_board.Cells[cell.row, cell.col].HasSpecial) return;

        if (_selectedCell == null)
        {
            _selectedCell = cell;
            _gameManager.SetState(GameState.Selecting);
            _gameManager.Audio?.Play(AudioCatalog.Event.UiClick);
            HighlightCell(cell.row, cell.col, true);
            return;
        }

        var previous = _selectedCell.Value;
        if (previous.row == cell.row && previous.col == cell.col)
        {
            Deselect();
            return;
        }

        HighlightCell(previous.row, previous.col, false);
        if (IsAdjacent(previous.row, previous.col, cell.row, cell.col))
        {
            _selectedCell = null;
            StartCoroutine(ExecuteSwap(previous.row, previous.col, cell.row, cell.col));
            return;
        }

        _selectedCell = cell;
        HighlightCell(cell.row, cell.col, true);
    }

    private void Deselect()
    {
        if (_selectedCell.HasValue)
        {
            HighlightCell(_selectedCell.Value.row, _selectedCell.Value.col, false);
            _selectedCell = null;
        }
        if (_gameManager.Flow != null && _gameManager.Flow.State == GameState.Selecting)
            _gameManager.SetState(GameState.Idle);
    }

    private bool IsAdjacent(int r1, int c1, int r2, int c2)
    {
        return Mathf.Abs(r1 - r2) + Mathf.Abs(c1 - c2) == 1;
    }

    private void HighlightCell(int row, int col, bool on)
    {
        if (_board.Cells[row, col].gameObject == null) return;
        var sr = _board.Cells[row, col].gameObject.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            sr.color = on ? new Color(1f, 1f, 1f, 0.6f) : Color.white;
        }
    }

    private IEnumerator ExecuteSwap(int r1, int c1, int r2, int c2)
    {
        // Route the whole swap+cascade+dead-board-check through the presenter
        // so future phases can hook particles/sfx and the shuffle runs after
        // every cascade settles.
        if (_gameManager.boardPresenter != null)
            yield return _gameManager.boardPresenter.PresentSwap(r1, c1, r2, c2);
        else
            yield return _gameManager.cascadeManager.RunCascade();
    }

    private IEnumerator ExecuteCombo(int r1, int c1, int r2, int c2)
    {
        // Special×special combo: both specials are consumed by the combo
        // handler (no normal swap). The handler runs the combined clear, then
        // the presenter's cascade + dead-board check.
        if (_gameManager.comboHandler != null)
            yield return _gameManager.comboHandler.ActivateCombo(r1, c1, r2, c2);
        else if (_gameManager.boardPresenter != null)
            yield return _gameManager.boardPresenter.PresentCascade();
        else
            yield return _gameManager.cascadeManager.RunCascade();
    }
}
