using System.Threading.Tasks;

namespace AutoTrans.Core.Interfaces
{
    public interface IInputSimulator
    {
        Task SendCtrlCAsync();
        Task SendCtrlVAsync();
    }
}
