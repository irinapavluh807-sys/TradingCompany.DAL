(function () {
    if (window.jQuery && $.validator) {
        $.validator.addMethod('deliverydate', function (value, element, isNew) {
            if (!value) return true;
            var day = new Date(value + 'T00:00:00');
            if (Number.isNaN(day.getTime()) || day.getFullYear() < 2000) return false;
            var today = new Date(); today.setHours(0, 0, 0, 0);
            return isNew !== 'true' || day >= today;
        });
        $.validator.unobtrusive.adapters.addSingleVal('deliverydate', 'new');
    }
})();
