using Microsoft.AspNetCore.Components;
using MixERP.Net.Entities;

namespace MixERP.Net.WebControls.TransactionViewFactory
{
    public partial class TransactionView
    {
        [Parameter]
        public string AddNewPath { get; set; }

        [Parameter]
        public string Book { get; set; }

        [Parameter]
        public string Catalog { get; set; }

        [Parameter]
        public FrequencyType DateFromFromFrequencyType { get; set; } //= Frequency.FiscalYearStartDate;

        [Parameter]
        public FrequencyType DateToFrequencyType { get; set; } //= Frequency.FiscalYearEndDate;

        [Parameter]
        public bool DisplayAddButton { get; set; }

        [Parameter]
        public bool DisplayApproveButton { get; set; }

        [Parameter]
        public bool DisplayFlagButton { get; set; }

        [Parameter]
        public bool DisplayPrintButton { get; set; }

        [Parameter]
        public bool DisplayRejectButton { get; set; }

        [Parameter]
        public string GridViewCssClass { get; set; }

        [Parameter]
        public string OfficeName { get; set; }

        [Parameter]
        public string PostedBy { get; set; }

        [Parameter]
        public string Reason { get; set; }

        [Parameter]
        public string ReferenceNumber { get; set; }

        [Parameter]
        public string StatementReference { get; set; }

        [Parameter]
        public string Status { get; set; }

        [Parameter]
        public string Text { get; set; }

        [Parameter]
        public string TranCode { get; set; }

        [Parameter]
        public long TranId { get; set; }

        [Parameter]
        public string VerifiedBy { get; set; }

        [Parameter]
        public int UserId { get; set; }

        [Parameter]
        public int OfficeId { get; set; }
    }
}
