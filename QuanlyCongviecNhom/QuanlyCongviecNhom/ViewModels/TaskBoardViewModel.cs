using System;
using System.Collections.Generic;
using System.Text;
using QuanlyCongviecNhom.ViewModels;
namespace QuanlyCongviecNhom.ViewModels
{
    public class TaskBoardViewModel : BaseViewModel
    {
        public int? CurrentProjectId { get; }
        public TaskBoardViewModel(int? projectId = null) => CurrentProjectId = projectId;
    }
}
