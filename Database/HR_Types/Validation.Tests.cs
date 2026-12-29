using System;
using System.Web.UI.WebControls;
using CRM;
class HRTypeValidationTests : HRTypePageBase {
 static void Check(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("PASS: "+name);}
 static void Main(){
  var p=new HRTypeValidationTests();var message=new Literal();int core=0,order=0;decimal? max=null;
  var maximum=new TextBox();var coreBox=new TextBox{Text="3"};var ar=new TextBox{Text="Synthetic Arabic"};var en=new TextBox{Text="Synthetic English"};
  Check(p.ReadValues(coreBox,ar,en,maximum,false,message,ref core,ref max)&&max==null,"Vacation maximum may be empty");
  Check(p.ReadValues(coreBox,ar,en,maximum,true,message,ref core,ref max)&&max==null,"Leave maximum may be empty");
  maximum.Text="0";Check(!p.ReadValues(coreBox,ar,en,maximum,false,message,ref core,ref max),"Explicit zero maximum rejected");
  maximum.Text="1.50";Check(!p.ReadValues(coreBox,ar,en,maximum,false,message,ref core,ref max),"Fractional vacation maximum rejected");
  Check(p.ReadValues(coreBox,ar,en,maximum,true,message,ref core,ref max)&&max==1.50m,"Fractional leave maximum retained");
  Check(p.ReadOrder(new TextBox{Text="0"},message,ref order)&&order==0,"Zero order accepted");
  Check(p.ReadOrder(new TextBox{Text="12"},message,ref order)&&order==12,"Positive order accepted");
  foreach(var v in new[]{"-1","1.5","2147483648",""})Check(!p.ReadOrder(new TextBox{Text=v},message,ref order),"Invalid order rejected: "+v);
 }
}
