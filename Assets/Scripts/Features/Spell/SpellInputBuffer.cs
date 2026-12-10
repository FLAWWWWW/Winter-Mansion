    using System.Collections.Generic;
    using System;

    public class SpellInputBuffer
    {
        private List<Direction> inputBuffer = new List<Direction>();
        private float timeSinceLastInput = 0f;
        private const float resetDelay = 3f;
        private int maxBufferSize = 3; // Maximum number of inputs to store in the buffer
        public Action<List<Direction>> OnSequenceComplete;
        public Action OnSequenceCancelled;

        public void AddInput(Direction direction)
        {
            inputBuffer.Add(direction);
            timeSinceLastInput = 0f;

            if (inputBuffer.Count >= maxBufferSize)
            {
                OnSequenceComplete?.Invoke(inputBuffer);
            }
        }

        public void Reset()
        {
            inputBuffer.Clear();
            timeSinceLastInput = 0f;
        }

        public void Tick(float deltaTime)
        {
            timeSinceLastInput += deltaTime;

            if (timeSinceLastInput >= resetDelay)
            {
                Reset();
                OnSequenceCancelled?.Invoke();
            }
        }
    }
