using System.Windows;
using System.Windows.Markup;

// Los recursos del control están en el propio TarjetaJuego.xaml (no hay temas aparte).
[assembly: ThemeInfo(ResourceDictionaryLocation.None, ResourceDictionaryLocation.SourceAssembly)]

// Espacio de nombres XML propio: al arrastrar la tarjeta desde el Cuadro de herramientas,
// el diseñador añade xmlns:comp="http://gamestation.local/componentes".
[assembly: XmlnsDefinition("http://gamestation.local/componentes", "Catalogo.Componentes")]
[assembly: XmlnsPrefix("http://gamestation.local/componentes", "comp")]
