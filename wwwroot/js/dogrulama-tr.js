// jQuery Validation için Türkçe sayı biçimi (virgül ondalık, nokta binlik)
(function ($) {
    if (!$ || !$.validator) return;

    var trSayi = /^-?(?:\d+|\d{1,3}(?:\.\d{3})+)(?:,\d+)?$/;

    function sayiyaCevir(metin) {
        return parseFloat(metin.replace(/\./g, '').replace(',', '.'));
    }

    $.validator.methods.number = function (value, element) {
        return this.optional(element) || trSayi.test(value);
    };

    $.validator.methods.range = function (value, element, param) {
        if (this.optional(element)) return true;
        var n = trSayi.test(value) ? sayiyaCevir(value) : NaN;
        return n >= Number(param[0]) && n <= Number(param[1]);
    };
})(window.jQuery);
