// Ondalık alanlarda hem virgül hem nokta girişini Türkçe sayı biçimine uyarlar
(function ($) {
    function noktaDuzelt(metin) {
        if (typeof metin !== 'string') return metin;
        var temiz = metin.trim();
        return /^-?\d+\.\d{1,2}$/.test(temiz) ? temiz.replace('.', ',') : temiz;
    }

    function alaniDuzelt(el) {
        if (!el || el.tagName !== 'INPUT') return;
        if (el.getAttribute('inputmode') === 'decimal' && el.value) {
            el.value = noktaDuzelt(el.value);
        }
    }

    document.addEventListener('change', function (e) {
        alaniDuzelt(e.target);
    });

    document.addEventListener('blur', function (e) {
        alaniDuzelt(e.target);
    }, true);

    document.addEventListener('submit', function (e) {
        var form = e.target;
        if (!form || !form.querySelectorAll) return;
        form.querySelectorAll('input[inputmode="decimal"]').forEach(alaniDuzelt);
    }, true);

    if (!$ || !$.validator) return;

    var trSayi = /^-?(?:\d+|\d{1,3}(?:\.\d{3})+)(?:,\d+)?$/;

    function sayiyaCevir(metin) {
        return parseFloat(noktaDuzelt(metin).replace(/\./g, '').replace(',', '.'));
    }

    $.validator.methods.number = function (value, element) {
        return this.optional(element) || trSayi.test(noktaDuzelt(value));
    };

    $.validator.methods.range = function (value, element, param) {
        if (this.optional(element)) return true;
        var duz = noktaDuzelt(value);
        var n = trSayi.test(duz) ? sayiyaCevir(duz) : NaN;
        return n >= Number(param[0]) && n <= Number(param[1]);
    };
})(window.jQuery);
