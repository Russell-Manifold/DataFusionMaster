﻿<%@ Page Language="C#" Async="true" AsyncTimeout="600" AutoEventWireup="true" CodeBehind="OSSalesOrders.aspx.cs" Inherits="SBMS.OSSalesOrders" %>
<%@ Register Src="~/CommonScripts.ascx" TagPrefix="uc" TagName="CommonScripts" %>
<!DOCTYPE html>
<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <title>Sales Orders</title>
    <link id="Link3" runat="server" rel="shortcut icon" href="images/datafusionicon.ico" type="image/x-icon" />
    <link id="Link4" runat="server" rel="icon" href="images/datafusionicon.ico" type="image/ico" />
    <link rel="stylesheet" href="prologue/assets/css/main.css" />
    <link href="lib/toastr/toastr.min.css" rel="stylesheet" />
   <script src="https://code.jquery.com/jquery-3.6.0.min.js"></script>
    <script  type="text/javascript" src="lib/toastr/toastr.min.js"></script>
    <script type="text/javascript" src="scripts/notifications.js"></script>
    <style>
        /* Grid checkboxes: the theme pads the drawn box 2.4rem to the right, so it sat right of its centred heading */
        .gridchk input[type="checkbox"] + label { padding-left: 0; padding-right: 0; }
        /* The theme's "table th { text-align:left }" beats a column's HeaderStyle-HorizontalAlign */
        .gridview th.th-right { text-align: right; }
        .gridview th.th-center { text-align: center; }
        /* Filter checkboxes laid out like the dropdown filters beside them: word on top, box centred below.
           The theme floats the hidden input, which dragged the drawn box to the left of its cell. */
        .sofilters td { vertical-align: top; }   /* every filter: label on top, all labels on one line */
        .filterchk { text-align: center; vertical-align: top; white-space: nowrap; padding: 0 .75em; }
        .filterchk > div { display: flex; align-items: center; justify-content: center; height: 2.9em; }   /* about the height of the dropdowns beside it */
        .filterchk input[type="checkbox"] { position: absolute; float: none; margin: 0; }
        .filterchk input[type="checkbox"] + label { padding: 0; font-size: 0; }
    </style>
</head>
<body>
    <form id="form1" runat="server">
         <asp:ScriptManager ID="ScriptManager1" runat="server"></asp:ScriptManager>
                 <uc:CommonScripts ID="CommonScripts" runat="server" />
        	<div id="header" >
     <div class="top">
         <!-- Logo -->
	            <div id="logo" >
		            <asp:Label ID="lblUsername" runat="server" Text="" Font-Size="Small" style="padding-top:0em; float:left"></asp:Label>   
                    <asp:LinkButton ID="lbtnLogOut" runat="server" style="font-size:0.9em; float:right" OnClick="lbtnLogOut_Click"  > Log Out</asp:LinkButton>
	            </div>

         <!-- Nav -->
	            <nav id="nav" >
		            <ul >
                        <li><asp:LinkButton ID="imgdash" runat="server" CssClass="buttonM" OnClick="imgdash_Click" ToolTip="Return to main dashboard">Dashboard</asp:LinkButton></li>
                        <li><asp:LinkButton ID="imgbRec" runat="server" CssClass="buttonM" OnClick="imgbRec_Click" ToolTip="Receive from Purchase Orders, allocate lot numbers">Purchase Orders</asp:LinkButton></li>
                        <li><asp:LinkButton ID="ibtnPickSlips" runat="server" CssClass="buttonM" OnClick="ibtnPickSlips_Click" ToolTip="View Sales Orders and picking slips, fulfill orders" >Sales Orders</asp:LinkButton></li>
                        <li><a href="Deliveries.aspx" class="buttonM" title="Deliveries made: picked and closed-off picking slips per Sales Order">Deliveries</a></li>
                        <li><asp:LinkButton ID="ibtnPickTrack" runat="server" CssClass="buttonM" OnClick="ibtnPickTrack_Click" ToolTip="Track all picking slips in a simple drag and drop process " >Picking Slip Tracking</asp:LinkButton></li>
                        <li><asp:LinkButton ID="ibtnStckCtl" runat="server" CssClass="buttonM" ToolTip="Inter Store Transfers, Stock adjustments, Stock Takes, Reporting" OnClick="ibtnStckCtl_Click" >Stock Control</asp:LinkButton></li>
                        <li>______________</li>
	       
                        <li><asp:LinkButton ID="ibtnJobTrack" runat="server" CssClass="buttonM" OnClick="ibtnJobTrack_Click" ToolTip="List of job cards with their sales order, customer and process."> Job Cards</asp:LinkButton></li>
                        <li><asp:LinkButton ID="ibtnFCasts" runat="server" CssClass="buttonM" OnClick="ibtnFCasts_Click" ToolTip="Ensure greater stock accuracy with sales forecasting"> Sales Forecasts</asp:LinkButton></li>
                        <asp:LinkButton ID="ibtnmrp" runat="server" CssClass="buttonM" OnClick="ibtnmrp_Click" ToolTip="What will run short, week by week, for finished goods and raw materials" Visible="false"></asp:LinkButton>
                        <li>______________</li>
                        <li><asp:LinkButton ID="ibtmWorksOrders" runat="server" CssClass="buttonM" OnClick="ibtmWorksOrders_Click" ToolTip="Create and view works orders for manufacturing or production" > Works Orders</asp:LinkButton></li>		
                        <li><asp:LinkButton ID="ibtmWOrdMgment" runat="server" CssClass="buttonM" OnClick="ibtmWOrdMgment_Click" ToolTip="Allocate raw materials to works orders and update stock levels on order completion." > Works Order Fulfillment</asp:LinkButton></li>		
                        <asp:LinkButton ID="ibtnRMD" runat="server" CssClass="buttonM" OnClick="ibtnRMD_Click" ToolTip="View RMD based on PO's, Sales orders, Works Orders." Visible="false"></asp:LinkButton>
		                <li>______________</li>
                        <li><a href="https://mydatafusion.online/learningCenter.aspx" class="buttonM icon fa-lightbulb" target="_blank"> Learning Hub >></a></li>
                        <%--<li><asp:LinkButton ID="lbtnDashSales" runat="server" CssClass="buttonM" OnClick="lbtnDashSales_Click" ToolTip="View Sales Analysis Dashboard" > Sales Dashboard<br /> (Coming Soon)</asp:LinkButton></li>--%>
                    </ul>
	            </nav>
     </div>
 </div>
            <div id="main">
        <div class="content">
            <div class="container">
                        <div class="row 150%">
                            <div class="col-12 col-12-wide" style="text-align: center">
                                <a href="https://mydatafusion.online" title="My Data Fusion website"><img src="images/Logo.png" style="border-radius: 0.25em; float: left" class="logoImg" /></a>
                                <asp:Image ID="imgCoImg" runat="server" Style="float: right" class="logoImg" />
                                <asp:LinkButton ID="lbtnSOs" runat="server" class="buttonC fa fa-chevron-circle-right" PostBackUrl="~/SalesOrdersIncomplete.aspx" style="float:left; margin:1em">&nbsp;Sales Order Tracking</asp:LinkButton>
                            </div>
                        </div>
                        <div class="row 150%">
                            <div class="col-12 col-12-wide">
                               <asp:UpdatePanel ID="UpdatePanel1" runat="server">
                            <ContentTemplate>
                                <asp:UpdateProgress ID="UpdateProgress1" runat="server" AssociatedUpdatePanelID="UpdatePanel1">
                                    <ProgressTemplate>
                                        <div style="position: fixed; text-align: center; height: 100%; width: 100%; top: 0; right: 0; left: 0; z-index: 9999999; background-color: #000000; opacity: 0.5;">
                                            <asp:Image ID="imgUpdateProgress" runat="server" ImageUrl="~/images/tenorwait.gif" AlternateText="Loading ..." ToolTip="Loading ..." style="padding: 10px;position:fixed;top:30%;left:40%; border-radius:1.5em" />
                                        </div>
                                      </ProgressTemplate>
                                </asp:UpdateProgress> 
                                <div style="display:none">
                                <asp:Label ID="lblDir" runat="server" Text=""></asp:Label>
                                </div> 
                                  <h3 style="line-height: 1em; margin:auto; text-align:center">Sales Orders <asp:Label ID="lblpoqty" runat="server" Text=""></asp:Label></h3>
                                <asp:Panel ID="Panel1" runat="server" DefaultButton="lbtnfind" style="width:100%">
                                    <table style="width: 100%" class="sofilters">
                                        <tr>
                                            <td style="padding:0 3px">Find (Cust/SO#/Ref)<br /><asp:TextBox ID="txtfind" runat="server"></asp:TextBox><asp:LinkButton ID="lbtnfind" runat="server" CssClass="fa fa-search buttonRed" OnClick="lbtnfind_Click" ToolTip="Search Sales Orders"></asp:LinkButton></td>
                                            <td style="text-align: center">Status<br /><asp:DropDownList ID="DDStatus" runat="server" Width="100px" AutoPostBack="true" OnSelectedIndexChanged="DDSOStatus_SelectedIndexChanged"></asp:DropDownList></td>
                                            <td style="text-align: center">SO Status<br /><asp:DropDownList ID="DDSOStatus" runat="server" Width="100px" AutoPostBack="true" OnSelectedIndexChanged="DDSOStatus_SelectedIndexChanged"></asp:DropDownList></td>
                                            <td style="text-align: center">Due Date <=<br /><asp:DropDownList ID="DDueDate" runat="server" Width="100px" AutoPostBack="true" OnSelectedIndexChanged="DDSOStatus_SelectedIndexChanged"></asp:DropDownList></td>
                                            <td style="text-align: center">Delivery<br /><asp:DropDownList ID="dlDelivery" runat="server" Width="100px" AutoPostBack="true" OnSelectedIndexChanged="DDSOStatus_SelectedIndexChanged"></asp:DropDownList></td>
                                            <td class="filterchk">Completed<div><asp:CheckBox ID="chkCompl" runat="server" Text=" " AutoPostBack="true" OnCheckedChanged="chkCompl_CheckedChanged" /></div></td>
                                            <td class="filterchk">Active<div><asp:CheckBox ID="chkActive" runat="server" Text=" " AutoPostBack="true" OnCheckedChanged="chkCompl_CheckedChanged" Checked="true" /></div></td>
                                            <td class="filterchk">Missing in Sage<div><asp:CheckBox ID="chkMissing" runat="server" Text=" " AutoPostBack="true" OnCheckedChanged="chkCompl_CheckedChanged" ToolTip="Orders that no longer exist in Sage (checked once a day). Open one and delete it if it was removed in Sage." /></div></td>
                                            <td style="vertical-align:bottom; padding-bottom:4px"><asp:LinkButton ID="lbtnDownload" runat="server" CssClass="fa fa-download buttonRed" ToolTip="Download to excel" OnClick="lbtnDownload_Click"></asp:LinkButton></td>
                                        </tr>
                                    </table>   
                                </asp:Panel>
                                <asp:GridView ID="GridPOs" runat="server" AutoGenerateColumns="false" CssClass="gridview" OnRowDataBound="GridPOs_RowDataBound" OnRowCommand="GridPOs_RowCommand" AllowSorting="true" OnSorting="GridPOs_Sorting" ToolTip="Open Sales Order">
                                    <HeaderStyle CssClass="gridViewHeader" />
                                    <FooterStyle CssClass="gridViewHeader" />
                                    <RowStyle CssClass="gridViewRow" />
                                    <AlternatingRowStyle CssClass="gridViewAltRow" />
                                    <PagerStyle CssClass="gridViewPager" />
                                    <PagerSettings Visible="true" Mode="Numeric" PageButtonCount="5" />
                                    <Columns>
                                        <asp:BoundField DataField="DocID" ReadOnly="True" />
                                        <asp:TemplateField HeaderText="SO #" ItemStyle-Width="6em" SortExpression="DocumentNumber" >
                                            <ItemTemplate >
                                                <asp:LinkButton ID="lbtnSO" CommandArgument='<%# Eval("DocGUID")%>' CommandName="lbtnSO" runat="server" Text='<%# Eval("DocumentNumber")%>' ToolTip="View Sales Order" style="color:#4A82AB; font-weight:600; padding: 0.5em; border:1px solid #4A82AB; border-radius:0.5em"  ></asp:LinkButton>
                                            </ItemTemplate>
                                        </asp:TemplateField>
                                        <asp:BoundField HeaderText="Customer" DataField="CustSupName" ReadOnly="True" SortExpression="CustSupName" />
                                        <asp:BoundField HeaderText="Address_3" DataField="DelAddress3" ReadOnly="True" SortExpression="DelAddress3" ItemStyle-CssClass="hidecolumn" HeaderStyle-CssClass="hidecolumn" />
                                        <asp:BoundField HeaderText="Reference" DataField="Reference" ReadOnly="True" SortExpression="Reference" />
                                        <asp:TemplateField HeaderText="Pick-Slip" ItemStyle-BackColor="Azure" ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center" SortExpression="LinkedPSNum">
                                            <ItemTemplate >
                                                <asp:LinkButton ID="lbtnPS" CommandArgument='<%# String.Format("{0} | {1}", Eval("DocGUID"), Eval("LinkedPSNum")) %>' CommandName="lbtnPS"  runat="server" Text='<%# Eval("LinkedPSNum")%>' ToolTip="View Picking Slip" style="color:#4A82AB; font-weight:600;" ></asp:LinkButton>
                                            </ItemTemplate>
                                        </asp:TemplateField>
                                        <asp:TemplateField HeaderText="Job Card" ItemStyle-BackColor="antiquewhite" ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center" SortExpression="LinkedJCNum">
                                            <ItemTemplate>
                                                <asp:LinkButton ID="lbtnJC" CommandArgument='<%# String.Format("{0} | {1}", Eval("DocGUID"), Eval("LinkedJCNum")) %>' CommandName="lbtnJC"  runat="server" Text='<%# Eval("LinkedJCNum")%>' ToolTip="View Job Card" style="color:#4A82AB; font-weight:600;"></asp:LinkButton>
                                            </ItemTemplate>
                                        </asp:TemplateField>
                                         <asp:BoundField HeaderText="Status" DataField="LinkedStatus" ReadOnly="True" HeaderStyle-HorizontalAlign="Center" ItemStyle-HorizontalAlign="Center" ItemStyle-Width="8em" SortExpression="LinkedStatus" />
                                        <asp:BoundField HeaderText="Due_Date" DataField="DueDelDate" ReadOnly="True" DataFormatString="{0:dd MMM yyyy}" ItemStyle-Width="8em" SortExpression="DueDelDate" />
                                        <asp:BoundField HeaderText="Total" DataField="Total" ReadOnly="True" DataFormatString="{0:# ###.00}" ItemStyle-HorizontalAlign="Right" HeaderStyle-HorizontalAlign="Right" HeaderStyle-CssClass="th-right" />  
                                        <asp:TemplateField HeaderText="Start" ItemStyle-HorizontalAlign="Center" SortExpression="Started" ItemStyle-Width="3em" HeaderStyle-HorizontalAlign="Center" HeaderStyle-CssClass="th-center">
                                            <ItemTemplate >
                                                <asp:CheckBox ID="chkstarted" runat="server" Checked='<%# Eval("Started")%>' Enabled="false" Text=" " CssClass="gridchk" />
                                            </ItemTemplate>
                                        </asp:TemplateField>
                                        <asp:TemplateField HeaderText="Compl" ItemStyle-HorizontalAlign="Center" ItemStyle-Width="3em" HeaderStyle-HorizontalAlign="Center" HeaderStyle-CssClass="th-center" ItemStyle-VerticalAlign="Bottom">
                                            <ItemTemplate>
                                                <asp:CheckBox ID="chkComplete" runat="server" Checked='<%# Eval("Complete") %>' Enabled="false" Text=" " CssClass="gridchk" />
                                            </ItemTemplate>
                                        </asp:TemplateField>
                                        <asp:BoundField HeaderText="SO_Status" DataField="Status" ReadOnly="True" HeaderStyle-HorizontalAlign="Center" ItemStyle-HorizontalAlign="Center" SortExpression="Status" />
                                        <asp:BoundField HeaderText="Delivery" DataField="DeliveryBy" ReadOnly="True" HeaderStyle-HorizontalAlign="Right" ItemStyle-HorizontalAlign="Right" SortExpression="DeliveryBy" ItemStyle-CssClass="hidecolumn" HeaderStyle-CssClass="hidecolumn" />
                                    </Columns>
                                </asp:GridView>
                            </ContentTemplate>
                            <Triggers>
                                <asp:PostBackTrigger ControlID="lbtnDownload" />
                                <asp:PostBackTrigger ControlID="imgbRec" />
                                <asp:PostBackTrigger ControlID="ibtnPickSlips" />
                            </Triggers>
                        </asp:UpdatePanel>
                            </div>
                        </div>
            </div>
        </div>

                <section id="footer" class="wrapper">
                    &nbsp;
                </section>
        </div>
    </form>
     <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
</body>
</html>
