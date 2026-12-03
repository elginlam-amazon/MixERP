//Called on DOM ready and, from MenuAccess.razor (OnAfterRenderAsync), after every interactive render that (re)binds
//the grid: Blazor replaces the prerendered grid and re-renders it on Show/Save, so the work below must be repeatable.
//The click handlers are delegated (namespaced, off().on()), so calling this function again never doubles them.
window.menuAccessInitialize = function () {
    var grid = $("#MenuAccessGridView");

    grid.find("input").removeAttr("disabled");

    $(document).off("click.menuAccess", "#CheckAllButton").on("click.menuAccess", "#CheckAllButton", function () {
        $("#MenuAccessGridView").find("input").prop("checked", true);
    });

    $(document).off("click.menuAccess", "#UncheckAllButton").on("click.menuAccess", "#UncheckAllButton", function () {
        $("#MenuAccessGridView").find("input").prop("checked", false);
    });

    $(document).off("click.menuAccess", "#MenuAccessGridView tr").on("click.menuAccess", "#MenuAccessGridView tr", function () {
        var el = $(this).find("input");
        el.prop("checked", !el.prop("checked"));
    });
};

$(function () {
    window.menuAccessInitialize();
});

//Writes the selected menu ids to #SelectedMenusHidden (as before) and also returns them, so that the Blazor Save
//handler can read the selection through IJSRuntime.
function updateSelection() {
    var selectedMenusHidden = $("#SelectedMenusHidden");
    var selectedElements = $("input:checked");
    var items = [];

    selectedElements.each(function () {
        var menuId = $(this).closest("tr").find("td:nth-child(3)").html();
        items.push(menuId);
    });

    selectedMenusHidden.val(items.join(","));

    return items.join(",");
};
