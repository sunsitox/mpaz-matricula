namespace MarcelaPaz.Web.Models;

/// <summary>
/// Nacionalidades que el paso 1 ofrece como sugerencia. Es una lista abierta:
/// el funcionario puede escribir otra si no aparece.
/// </summary>
public static class Nacionalidades
{
    public static IReadOnlyList<string> Todas { get; } = new[]
    {
        "Afgana", "Albanesa", "Alemana", "Andorrana",
        "Angoleña", "Antiguana", "Argentina", "Armenia",
        "Australiana", "Austríaca", "Azerbaiyana", "Bahameña",
        "Bangladesí", "Barbadense", "Bareiní", "Belga",
        "Beliceña", "Beninesa", "Bielorrusa", "Birmana",
        "Bisauguineana", "Boliviana", "Bosnia", "Botsuanesa",
        "Brasileña", "Británica", "Bruneana", "Burundesa",
        "Butanesa", "Búlgara", "Caboverdiana", "Camboyana",
        "Camerunesa", "Canadiense", "Catarí", "Chadiana",
        "Checa", "Chilena", "China", "Chipriota",
        "Colombiana", "Comorense", "Congoleña", "Coreana",
        "Costarricense", "Croata", "Cubana", "Danesa",
        "Dominicana", "Dominiquesa", "Ecuatoguineana", "Ecuatoriana",
        "Egipcia", "Emiratí", "Eritrea", "Eslovaca",
        "Eslovena", "Española", "Estadounidense", "Estonia",
        "Etíope", "Filipina", "Finlandesa", "Fiyiana",
        "Francesa", "Gabonesa", "Gambiana", "Georgiana",
        "Ghanesa", "Granadina", "Griega", "Guatemalteca",
        "Guineana", "Guyanesa", "Haitiana", "Holandesa",
        "Hondureña", "Húngara", "India", "Indonesia",
        "Iraní", "Iraquí", "Irlandesa", "Islandesa",
        "Israelí", "Italiana", "Jamaiquina", "Japonesa",
        "Jordana", "Kazaja", "Kenyana", "Kirguís",
        "Kiribatiana", "Kuwaití", "Laosiana", "Lesotense",
        "Letona", "Libanesa", "Liberiana", "Libia",
        "Liechtensteiniana", "Lituana", "Luxemburguesa", "Macedónica",
        "Malasia", "Malauí", "Maldiva", "Maliense",
        "Maltesa", "Marroquí", "Marshalesa", "Mauriciana",
        "Mauritana", "Mexicana", "Micronesia", "Moldava",
        "Monegasca", "Mongola", "Montenegrina", "Mozambiqueña",
        "Namibia", "Nauruana", "Neozelandesa", "Nepalí",
        "Nicaragüense", "Nigeriana", "Nigerina", "Noruega",
        "Omaní", "Pakistaní", "Palauana", "Palestina",
        "Panameña", "Papuana", "Paraguaya", "Peruana",
        "Polaca", "Portuguesa", "Ruandesa", "Rumana",
        "Rusa", "Salomonense", "Salvadoreña", "Samoana",
        "Sancristobaleña", "Sanmarinense", "Santalucense", "Santotomense",
        "Sanvicentina", "Saudita", "Senegalesa", "Serbia",
        "Seychelense", "Sierraleonesa", "Singapurense", "Siria",
        "Somalí", "Srilanquesa", "Suazi", "Sudafricana",
        "Sudanesa", "Sudsudanesa", "Sueca", "Suiza",
        "Surinamesa", "Tailandesa", "Taiwanesa", "Tanzana",
        "Tayika", "Timorense", "Togolesa", "Tongana",
        "Trinitense", "Tunecina", "Turca", "Turcomana",
        "Tuvaluana", "Ucraniana", "Ugandesa", "Uruguaya",
        "Uzbeka", "Vanuatuense", "Vaticana", "Venezolana",
        "Vietnamita", "Yemení", "Yibutiana", "Zambiana",
        "Zimbabuense",
    };
}
