var cancelButton;
var withdrawDiv;
var withdrawAnchor;
var viewReportAnchor;
var emailHidden;
var okButton;

//The bindings below are namespaced (".tcl") and use off().on() so that they can be applied again when the
//TransactionChecklistForm component is rendered again in the same page session (Blazor interactive navigation, or
//after a server event handler that formerly reloaded the page). The script itself is only delivered once per
//session, so the component calls initializeTransactionChecklist() on every later mount and after its handlers.
window.initializeTransactionChecklist = function () {
    cancelButton = $("#CancelButton");
    withdrawDiv = $("#WithdrawDiv");
    withdrawAnchor = $("#WithdrawAnchor");
    viewReportAnchor = $("#ViewReportAnchor");
    emailHidden = $("#EmailHidden");
    okButton = $("#OKButton");

    $(document).ready(function () {
        if (withdrawAnchor.length) {
            if (withdrawDiv) {
                withdrawDiv.position({
                    my: "left top",
                    at: "right top",
                    of: withdrawAnchor,
                    collision: "flip"
                });

                withdrawDiv.hide();
            };

            withdrawAnchor.off("click.tcl").on("click.tcl", function () {
                withdrawDiv.toggle(200);
            });
        };

        var url = viewReportAnchor.attr("data-url");

        if (url) {
            prepareEmail(url);
        };
    });

    okButton.off("click.tcl").on("click.tcl", function () {
        emailHidden.val("");
    });

    cancelButton.off("click.tcl").on("click.tcl", function () {
        withdrawDiv.toggle(200);
    });
};

function prepareEmail(url) {
    $.get(
        url,
        function (response) {
            emailHidden.val(response);
        });
};

window.initializeTransactionChecklist();
