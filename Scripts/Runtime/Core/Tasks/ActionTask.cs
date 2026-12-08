using System.Threading;
using UnityEngine;
using Z3.NodeGraph.Core;

namespace Z3.NodeGraph.Tasks
{
    public abstract class ActionTask : Task
    {
        public State State { get; protected set; } = State.Ready;

        // Block set
        protected float NodeActivationTime { get; private set; }
        public float NodeRunningTime => Time.time - NodeActivationTime;

        // TODO: Review it
        // EndAction outside an update leaves StopAction pending until the next update or StopTask
        private bool forceStop;

        private CancellationTokenSource runCancellation;

        public State UpdateActionTask()
        {
            if (forceStop)
            {
                StopRun();
                return State;
            }

            // Update if is running
            if (State == State.Running)
            {
                UpdateAction();
                if (State != State.Running)
                {
                    StopRun();
                }
                return State;
            }

            // Start
            State = State.Running;
            NodeActivationTime = Time.time;
            StartAction();

            // Check state
            if (State != State.Running)
            {
                StopRun();
                return State;
            }

            // Update
            if (State == State.Running)
            {
                UpdateAction();
                if (State != State.Running)
                {
                    StopRun();
                }
                return State;
            }
            return State;
        }

        public void StopTask()
        {
            if (State != State.Running && !forceStop)
                return;

            StopAction();
            State = State.Resting;
            forceStop = false;
            CancelRun();
        }

        private void StopRun()
        {
            StopAction();
            forceStop = false;
            CancelRun();
        }

        private void CancelRun()
        {
            if (runCancellation == null)
                return;

            runCancellation.Cancel();
            runCancellation.Dispose();
            runCancellation = null;
        }

        /// <summary> Canceled when the action stops. Read it before the first await and pass it down </summary>
        protected CancellationToken GetCancellationToken()
        {
            if (State != State.Running)
                return new(true);

            runCancellation ??= CreateLinkedTokenSource();
            return runCancellation.Token;
        }

        protected void EndAction()
        { 
            forceStop = true;
            State = State.Success;
        }

        protected void EndActionAsFailure()
        {
            forceStop = true;            
            State = State.Failure;
        }

        protected virtual void StartAction() { }

        /// <summary> It will be called after running, if you don't call EndAction  </summary>
        protected virtual void UpdateAction() { }
        protected virtual void StopAction() { }
    }
}
