global using static Arsenal.Idioma;
using System;
using System.IO;
using System.Linq;
using System.Globalization;

namespace Arsenal;
internal static partial class Idioma {
    internal static readonly string[] Codigos={"pt","en","es"};
    internal static readonly string[] Idiomas={"Português (Brasil)","English","Español"};
    internal static int Numero {get;private set;}
    internal static string Codigo=>Codigos[Numero];
    internal static string Tr(string original){
        var t=Textos[original];
        return Numero switch{1=>t.en,2=>t.es,_=>original};
    }
    internal static string[][] Variantes(string chave){
        var t=Textos[chave];
        var partes=new[]{chave.Split('|'),t.en.Split('|'),t.es.Split('|')};
        if(partes.Any(v=>v.Length!=partes[0].Length))throw new InvalidDataException(chave);
        return partes;
    }
    internal static string Erro(Exception erro){
        if(erro is InvalidDataException){
            if(Textos.ContainsKey(erro.Message))return Tr(erro.Message);
            if(Textos.Values.Any(t=>t.en==erro.Message||t.es==erro.Message))return erro.Message;
            return Tr("Save corrompido ou incompatível.");
        }
        if(erro is IOException or UnauthorizedAccessException)
            return Tr("O arquivo está em uso ou não pode ser acessado. Confira as permissões e tente de novo.");
        return Tr("Não foi possível concluir a operação. Confira os arquivos e tente de novo.");
    }
    static readonly string sistema=CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
    internal static string LerIdioma(string arq,string padrao=null){
        try{
            if(File.Exists(arq)&&new FileInfo(arq).Length<=24){
                var escolha=File.ReadAllText(arq).Trim();
                if(Codigos.Contains(escolha))return escolha;
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
        var idioma=padrao??sistema;
        return Codigos.Contains(idioma)?idioma:"en";
    }
    internal static void Usar(string codigo){
        Numero=Array.IndexOf(Codigos,codigo);
        if(Numero<0)Numero=1;
        var cultura=CultureInfo.GetCultureInfo(Numero switch{0=>"pt-BR",2=>"es-ES",_=>"en-US"});
        CultureInfo.CurrentCulture=cultura;
        CultureInfo.CurrentUICulture=cultura;
    }
    internal static bool SalvarIdioma(string arq){
#if ENSAIO
        if(!Path.GetFullPath(arq).StartsWith(AppContext.BaseDirectory,StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Destino de idioma fora do ensaio.");
#endif
        var temporario=arq+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(arq));
            try{
                File.WriteAllText(temporario,Codigo);
                File.Move(temporario,arq,true);
                return true;
            }finally{if(File.Exists(temporario))File.Delete(temporario);}
        }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
    }
}
