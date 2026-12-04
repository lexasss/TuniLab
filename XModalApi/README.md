# X-Modal system API

The tool implements all functionality required to connect to [X-Modal data streaming service](https://codeberg.org/roberto-fusco/xmodal-system/) 
and publish data to it or subscribe to data from it. 

It may connect to the service as a client with either dynamic or static channel declaration. 
Static client (`StaticClient`) requires all input and output channels to be predefined in `designer/input_catalog.json` or `designer/output_catalog.json`, correspondinly.
A dynamic client can either publish data (to be *input* in X-Modal terminology) or listen for data (to be *output* in X-Modal terminology), 
and therefore the clients are called `LiveInput` and `LiveOutput`, respectively, 
making the naming somewhat confusing as `LiveInput` actually streams data to X-Modal and `LiveOutput` receives data from X-Modal.

The stand-alone library is published on GitHub as [XModalApi](https://github.com/lexasss/XModal) and contains examples of how to use the API.
This project will try to be in sync with the original source, but some differences may exist.
