function htmlKacis(deger) {
  return $("<div>").text(deger == null ? "" : String(deger)).html();
}

function paraYaz(tutar) {
  return Number(tutar).toLocaleString("tr-TR", {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2
  }) + " TL";
}
