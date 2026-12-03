function displayPreview() {
    var background_color_textbox = $("#background_color_textbox");
    var foreground_color_textbox = $("#foreground_color_textbox");

    var background = background_color_textbox.val();
    var foreground = foreground_color_textbox.val();
    $(".lorem.ipsum").css("background-color", "#" + background);
    $(".lorem.ipsum").css("color", "#" + foreground);

};


//This event was called by ASP.net AJAX (Page_EndRequest) during
//asynchronous partial page rendering. ASP.NET AJAX no longer exists:
//the Scrud form is a Blazor component that re-renders through the circuit,
//so the Flags screen calls it from a MutationObserver (see observeFlagsScrud below).
function AsyncListener() {
    //At this point, the GridView should have already been reloaded.
    //So, load color information on the grid once again.
    loadColor();
    displayPreview();
    addColorPicker();
};


$(document).ready(function () {
    loadColor();
    addColorPicker();
    observeFlagsScrud();
});

//Replaces the ASP.NET AJAX endRequest -> AsyncListener() trigger.
//Blazor re-renders the Scrud form (grid refresh, add, edit, save, cancel, delete, paging) inside
//#FlagsScrudContainer, and the first interactive render may replace the prerendered container itself.
//Every such DOM change is collected and, debounced, AsyncListener() is run once the re-render has settled.
function observeFlagsScrud() {
    if (typeof MutationObserver === "undefined" || window.flagsScrudObserver) {
        return;
    };

    var timer = null;

    var isFlagsScrudMutation = function (mutation) {
        var target = mutation.target;

        if (target && target.nodeType === 1 && $(target).closest("#FlagsScrudContainer").length) {
            return true;
        };

        for (var i = 0; i < mutation.addedNodes.length; i++) {
            var node = mutation.addedNodes[i];

            if (node.nodeType === 1 && (node.id === "FlagsScrudContainer" || $(node).find("#FlagsScrudContainer").length)) {
                return true;
            };
        };

        return false;
    };

    var run = function () {
        timer = null;

        if (!$("#FlagsScrudContainer").length) {
            return;
        };

        //Do not observe the changes made by AsyncListener itself.
        observer.disconnect();

        try {
            AsyncListener();
        } finally {
            observer.takeRecords();
            observer.observe(document.body, { childList: true, subtree: true });
        };
    };

    var observer = new MutationObserver(function (mutations) {
        var relevant = false;

        for (var i = 0; i < mutations.length; i++) {
            if (isFlagsScrudMutation(mutations[i])) {
                relevant = true;
                break;
            };
        };

        if (!relevant) {
            return;
        };

        if (timer) {
            clearTimeout(timer);
        };

        timer = setTimeout(run, 100);
    });

    observer.observe(document.body, { childList: true, subtree: true });
    window.flagsScrudObserver = observer;
};

function scrudCustomValidator() {
    $(".lorem.ipsum").hide(500);
};

function addColorPicker() {

    //Idempotent: AsyncListener runs after every Scrud re-render, so only the color inputs
    //that do not have a color picker yet are initialized.
    var inputs = $('.color').not('[data-flags-colorpicker]');
    inputs.attr('data-flags-colorpicker', 'true');

    inputs.colorpicker({
        parts: 'full',
        alpha: true,
        open: function () {
            $(".lorem.ipsum").show(500);
        },
        select: function () {
            displayPreview();
        },
        colorFormat: 'RGBA'
    });

};

var loadColor = function () {
    //Get an instance of the form grid.
    var grid = $("#FormGridView");

    //Set position of the column which contains color value.
    var bgColorColumnPos = "4";
    var fgColorColumnPos = "5";

    //Iterate through all the rows of the grid.
    grid.find("tr").each(function () {

        //Get the current row instance from the loop.
        var row = $(this);

        //Read the color value from the associated column.
        var background = row.find("td:nth-child(" + bgColorColumnPos + ")").html();
        var foreground = row.find("td:nth-child(" + fgColorColumnPos + ")").html();

        if (background) {
            row.css("background", background);
        }

        if (foreground) {
            row.find("td").css("color", foreground);
        }

        //Iterate through all the columns of the current row.
        row.find("td").each(function () {
            //Prevent border display by unsetting the border information for each cell.
            $(this).css("border", "none");
        });

    });
};