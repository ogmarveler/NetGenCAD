 
# ![Logo](Assets/Images/logo.png) NetGenCAD Shape Creation Guide
###### 
#### Description
* Welcome to the NetGenCAD Shape Creation Guide! This tutorial covers the basics of defining and generating custom shapes used in OpenSCAD.
###### 
#### Layout of Custom Shape Designer
* 5 sections: apply custom axis, create new shape / import existing one, inputs for new polyhedron, list of points in the shape, and faces containing the points. 
* Once a face is added to the shape, it will appear in the Faces table, along with its parameters. 
* To view the shape in OpenSCAD, simply click the **Preview Shape** button, which will open the corresponding SCAD file.
###### 
#### Saved Shape Table (Read-Only)
###### 
* Once a shape is saved, it will appear in the Saved Shapes table. 
* This table is read-only and cannot be edited directly, e.g. (`data_pyramid` example below).
* To make changes to a saved shape, you must first import it into the designer using the **Import Shape** button. 
* After making the desired changes, you can save the updated shape with the same name.
###### 
###### 
<![DesignerObject](Assets/Images/polyhedronInputsDark.png)>
###### 
###### 
## Apply a Custom Axis
###### 
| Steps                                                                         | Requirements / Options                  | Default Value |
| ----------------------------------------------------------------------------- |:---------------------------------------:|:-------------:|
| 1. Open **Create** menu, select **Create New Shape**                          |                                         |               |
| 2. Select an **Axis Type** to filter saved axes                               |       Metric (mm) or Imperial (in)      | Metric (mm)   |
| 3. Choose a saved axis in **Select Axis**                                     |     Dark or Light X x Y x Z mm or in    | <required>    |
| 4. Enter numeric **Adjust X** (moves start point)                             |     Units displayed in mm or inches     | Optional, 0   |
| 5. Enter numeric **Adjust Y** (moves start point)                             |     Units displayed in mm or inches     | Optional, 0   |
| 6. Enter numeric **Adjust Z** (moves start point)                             |     Units displayed in mm or inches     | Optional, 0   |
###### 
###### 
## Creating A New Shape
###### 
| Steps                                                                         | Requirements / Options                  | Default Value |
| ----------------------------------------------------------------------------- |:---------------------------------------:|:-------------:|
| 7. Enter a **Shape Name** (main identifier)                                   |           <Set Shape Name>              | <required>    |
| 8. Select a **Unit Type** (Imperial or Metric)                                |       Metric (mm) or Imperial (in)      | Metric (mm)   |
| 9. Enter a point or face **Description**                                      |        <Set Point or Face Description>  | <required>    |
| 10. Select an **Apply To** type (point or face)                               |    Points or Faces                      | Points        |
###### 
###### 
## Setting Inputs for New Point
###### 
| Steps                                                                         | Requirements / Options                  | Default Value |
| ----------------------------------------------------------------------------- |:---------------------------------------:|:-------------:|
| 11. Enter numeric **X Coordinate** (point position)                           |     Units displayed in mm or inches     | 0             |
| 12. Enter numeric **Y Coordinate** (point position)                           |     Units displayed in mm or inches     | 0             |
| 13. Enter numeric **Z Coordinate** (point position)                           |     Units displayed in mm or inches     | 0             |
| 14. Enter numeric **Point ID** (auto or manual)                               |       0 and above (integer only)        | 0             |
###### 
###### 
## Setting Inputs for New Face
###### 
| Steps                                                                         | Requirements / Options                  | Default Value |
| ----------------------------------------------------------------------------- |:---------------------------------------:|:-------------:|
| 11. Enter numeric **Face Points** (comma-separated)                           | OpenSCAD syntax require open/close [..] | <required>    |
| 12. Enter numeric **Face ID** (auto or manual)                                |       0 and above (integer only)        | 0             |
###### 
###### 
## Shape Action Buttons
###### 
| Steps                                                                         | Requirements / Options                  | Default Value |
| ----------------------------------------------------------------------------- |:---------------------------------------:|:-------------:|
| 1. **Create Point or Face** - add or update in shape                          | Required inputs for point or face       |               |
| 2. **Import Shape** - load by existing shape name                             | Shape Name                              |               |
| 3. **Clear Shape** - clear inputs, tables, and name                           |                                         |               |
| 4. **Clear Inputs** - clear entered point or face inputs                      |                                         |               |
| 5. **Preview Shape** - preview the shape in OpenSCAD                          | <Shape must contain at least one face>  |               |
| 6. **Save Shape** - save shape for use in an object                           |                                         |               |
| 7. **View Code** - view generated OpenSCAD code                               |                                         |               |
| 8. **All Solids** - update objects using this shape                           | <Shape must be saved first>             |               |
###### 
###### 
## Points and Faces Tables Actions
###### 
| Actions                                                                       | Requirements / Options                  | Default Value |
| ----------------------------------------------------------------------------- |:---------------------------------------:|:-------------:|
| 1. **Trash Bin Icon** - remove the selected row                               |       Points or Faces Table             |               |
| 2. **Sorting** - click column headers (shift + click)                         |       Points or Faces Table             |               |
###### 
###### 
## Generated SCAD Files
###### 
| Files                                   | Usage In Your SCAD File / Description                  | Optional parameters |
| --------------------------------------- |:------------------------------------------------------:|:-------------------:|
| Scad/Axes/custom_axis_name.scad         | use <Axes/axes.scad>; Get_Custom_Axis_Name();          | colorVal, alpha     |
| Scad/Solids/polyhedronName_shape.scad   | polyhedron shape preview file                          |                     |