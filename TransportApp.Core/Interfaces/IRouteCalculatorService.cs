using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TransportApp.Core.Interfaces
{
    public interface IRouteCalculatorService
    {
        Task<decimal> CalculateDistanceKmAsync(string startPoint, string endPoint);
    }
}
