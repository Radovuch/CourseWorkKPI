(function () {
    const bikeSelect = document.getElementById('BikeId');
    const hoursInput = document.getElementById('PlannedHours');
    const preview = document.getElementById('cost-preview');
    if (!bikeSelect || !hoursInput || !preview) return;

    function update() {
        const option = bikeSelect.options[bikeSelect.selectedIndex];
        const rate = option ? parseInt(option.dataset.rate || '0', 10) : 0;
        const hours = parseInt(hoursInput.value || '0', 10);
        if (rate > 0 && hours >= 1 && hours <= 72) {
            preview.textContent = (rate * hours).toFixed(2).replace('.', ',') + ' грн';
        } else {
            preview.textContent = '—';
        }
    }

    bikeSelect.addEventListener('change', update);
    hoursInput.addEventListener('input', update);
    update();
})();
