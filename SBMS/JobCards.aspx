<%@ Page Language="C#" Async="true" AsyncTimeout="600" AutoEventWireup="true" CodeBehind="JobCards.aspx.cs" Inherits="SBMS.JobCards" %>
<%@ Register Src="~/CommonScripts.ascx" TagPrefix="uc" TagName="CommonScripts" %>
<!DOCTYPE html>
<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <title>Job Cards</title>
    <link id="Link3" runat="server" rel="shortcut icon" href="images/datafusionicon.ico" type="image/x-icon" />
    <link id="Link4" runat="server" rel="icon" href="images/datafusionicon.ico" type="image/ico" />
    <link rel="stylesheet" href="prologue/assets/css/main.css" />
    <style>
        /* Grid checkboxes: the theme pads the drawn box 2.4rem to the right, so it sat right of its centred heading */
        .gridchk input[type="checkbox"] + label { padding-left: 0; padding-right: 0; }
        .gridview th.th-center { text-align: center; }
    </style>
</head>
<body>
    <form id="form1" runat="server">
        <asp:ScriptManager ID="ScriptManager1" runat="server"></asp:ScriptManager>
        <uc:CommonScripts ID="CommonScripts" runat="server" />
        <div id="header">
            <div class="top">
                <div id="logo">
                    <asp:LinkButton ID="lbtnLogOut" runat="server" style="font-size:0.9em; float:right" OnClick="lbtnLogOut_Click"> Log Out</asp:LinkButton>
                </div>
                <nav id="nav">
                    <ul>
                        <li><a href="Dashboard.aspx?user=<%= CurrentUser.UserGuiD %>" class="buttonM" title="Return to main dashboard">Dashboard</a></li>
                        <li><a href="OSPurchaseOrders.aspx?user=<%= CurrentUser.UserGuiD %>" class="buttonM" title="Receive from Purchase Orders, allocate lot numbers">Purchase Orders</a></li>
                        <li><a href="OSSalesOrders.aspx?user=<%= CurrentUser.UserGuiD %>" class="buttonM" title="View Sales Orders and picking slips, fulfill orders">Sales Orders</a></li>
                        <li>______________</li>
                        <li><a href="https://mydatafusion.online/learningCenter.aspx" class="buttonM icon fa-lightbulb" target="_blank"> Learning Hub >></a></li>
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
                            <a href="JobTracking.aspx?user=<%= CurrentUser.UserGuiD %>" class="buttonC fa fa-chevron-circle-right" style="float:left; margin:1em">&nbsp;Job Card Tracking</a>
                        </div>
                    </div>
                    <div class="row 150%">
                        <div class="col-12 col-12-wide">
                            <asp:UpdatePanel ID="UpdatePanel1" runat="server">
                                <ContentTemplate>
                                    <h3 style="line-height: 1em; margin:auto; text-align:center">Job Cards <asp:Label ID="lblQty" runat="server" Text=""></asp:Label></h3>
                                    <asp:Panel ID="pnlSearch" runat="server" DefaultButton="lbtnFind" style="width:100%">
                                        <table style="width: 100%">
                                            <tr>
                                                <td style="padding:0 3px">Find (JC#/Cust/SO#/Ref)<br /><asp:TextBox ID="txtFind" runat="server"></asp:TextBox><asp:LinkButton ID="lbtnFind" runat="server" CssClass="fa fa-search buttonRed" OnClick="Filter_Changed" ToolTip="Search Job Cards"></asp:LinkButton></td>
                                                <td style="text-align: center">Status<br />
                                                    <asp:DropDownList ID="DDStatus" runat="server" Width="120px" AutoPostBack="true" OnSelectedIndexChanged="Filter_Changed">
                                                        <asp:ListItem Value="open">Open</asp:ListItem>
                                                        <asp:ListItem Value="all">All</asp:ListItem>
                                                        <asp:ListItem Value="done">Completed</asp:ListItem>
                                                    </asp:DropDownList></td>
                                                <td style="text-align: center">Due Date <=<br /><asp:DropDownList ID="DDueDate" runat="server" Width="100px" AutoPostBack="true" OnSelectedIndexChanged="Filter_Changed"></asp:DropDownList></td>
                                            </tr>
                                        </table>
                                    </asp:Panel>
                                    <asp:GridView ID="GridCards" runat="server" AutoGenerateColumns="false" CssClass="gridview" AllowSorting="true" OnSorting="GridCards_Sorting" EmptyDataText="No job cards match.">
                                        <HeaderStyle CssClass="gridViewHeader" />
                                        <RowStyle CssClass="gridViewRow" />
                                        <AlternatingRowStyle CssClass="gridViewAltRow" />
                                        <Columns>
                                            <asp:TemplateField HeaderText="Job Card" SortExpression="JCNumber" ItemStyle-Width="8em">
                                                <ItemTemplate>
                                                    <asp:HyperLink ID="lnkCard" runat="server" Text='<%# Eval("JCNumber") %>' ToolTip="View Job Card" style="display:inline-block; box-sizing:border-box; width:6.3em; text-align:left; color:#4A82AB; font-weight:600; padding: 0.5em; border:1px solid #4A82AB; border-radius:0.5em"
                                                        NavigateUrl='<%# Eval("SOGuid") == null ? "" : "~/JobCard.aspx?docid=" + Eval("SOGuid") %>'></asp:HyperLink>
                                                </ItemTemplate>
                                            </asp:TemplateField>
                                            <asp:BoundField HeaderText="Customer" DataField="Customer" SortExpression="Customer" />
                                            <asp:TemplateField HeaderText="Sales Order" SortExpression="SONumber" ItemStyle-Width="8em" ItemStyle-BackColor="Azure" ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center">
                                                <ItemTemplate>
                                                    <asp:HyperLink ID="lnkSO" runat="server" Text='<%# Eval("SONumber") %>' ToolTip="View Sales Order" style="color:#4A82AB; font-weight:600;"
                                                        NavigateUrl='<%# Eval("SOGuid") == null ? "" : "~/SalesOrder.aspx?docid=" + Eval("SOGuid") %>'></asp:HyperLink>
                                                </ItemTemplate>
                                            </asp:TemplateField>
                                            <asp:BoundField HeaderText="Reference" DataField="Reference" SortExpression="Reference" />
                                            <asp:BoundField HeaderText="Process" DataField="Process" SortExpression="Process" ItemStyle-Width="10em" />
                                            <asp:BoundField HeaderText="Created" DataField="Created" SortExpression="Created" DataFormatString="{0:dd MMM yyyy}" ItemStyle-Width="8em" />
                                            <asp:BoundField HeaderText="Due Date" DataField="Due" SortExpression="Due" DataFormatString="{0:dd MMM yyyy}" ItemStyle-Width="8em" />
                                            <asp:TemplateField HeaderText="Start" SortExpression="Started" ItemStyle-Width="3em" ItemStyle-HorizontalAlign="Center" HeaderStyle-CssClass="th-center">
                                                <ItemTemplate>
                                                    <asp:CheckBox ID="chkStarted" runat="server" Checked='<%# Eval("Started") %>' Enabled="false" Text=" " CssClass="gridchk" />
                                                </ItemTemplate>
                                            </asp:TemplateField>
                                            <asp:TemplateField HeaderText="Compl" SortExpression="Complete" ItemStyle-Width="3em" ItemStyle-HorizontalAlign="Center" HeaderStyle-CssClass="th-center">
                                                <ItemTemplate>
                                                    <asp:CheckBox ID="chkComplete" runat="server" Checked='<%# Eval("Complete") %>' Enabled="false" Text=" " CssClass="gridchk" />
                                                </ItemTemplate>
                                            </asp:TemplateField>
                                        </Columns>
                                    </asp:GridView>
                                </ContentTemplate>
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
</body>
</html>
